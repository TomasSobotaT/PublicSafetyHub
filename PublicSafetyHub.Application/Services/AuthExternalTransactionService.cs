using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using OpenIddict.Abstractions;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Application.Services;

public sealed class AuthExternalTransactionService : IAuthExternalTransactionService
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private static readonly TimeSpan EmailConfirmationLifetime = TimeSpan.FromMinutes(15);

    private const int Capacity = 4096;

    private const int TokenLength = 43;

    private readonly Lock gate = new();

    private readonly Dictionary<string, ExternalAuthTransaction> externalLoginTransactions = new(StringComparer.Ordinal);

    private readonly Dictionary<string, ExternalEmailConfirmation> emailConfirmations = new(StringComparer.Ordinal);

    public ExternalAuthTransactionTicket CreateTransaction(OpenIddictRequest request, AuthTransactionPurpose purpose, string provider)
    {
        if (purpose != AuthTransactionPurpose.ExternalLogin || string.IsNullOrWhiteSpace(provider))
        {
            return null;
        }

        var parameters = request.GetParameters().ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal);

        lock (gate)
        {
            var now = DateTime.UtcNow;
            RemoveExpiredTransactionsLocked(now);

            if (externalLoginTransactions.Count >= Capacity)
            {
                return null;
            }

            var transactionId = GenerateToken();
            var flow = GenerateToken();
            var expiresAt = now.Add(Lifetime);

            externalLoginTransactions.Add(transactionId, new ExternalAuthTransaction
            {
                TransactionId = transactionId,
                Flow = flow,
                Purpose = purpose,
                Provider = provider,
                Parameters = parameters,
                ExpiresAt = expiresAt
            });

            return new ExternalAuthTransactionTicket
            {
                TransactionId = transactionId,
                Flow = flow,
                ExpiresAt = expiresAt
            };
        }
    }

    public bool TryCompleteCallback(string transactionId, string flow, string provider, int userId, string securityStamp)
    {
        if (userId <= 0 || string.IsNullOrWhiteSpace(securityStamp))
        {
            return false;
        }

        lock (gate)
        {
            if (!TryGetValidTransactionLocked(transactionId, flow, out var transaction) || transaction.Phase != ExternalAuthTransactionPhase.WaitingForProvider || !string.Equals(transaction.Provider, provider, StringComparison.Ordinal))
            {
                return false;
            }

            transaction.UserId = userId;
            transaction.SecurityStamp = securityStamp;
            transaction.Phase = ExternalAuthTransactionPhase.ReadyToAuthorize;

            return true;
        }
    }

    public bool TryMoveToRegistrationConsent(ExternalCallbackData callback)
    {
        if (string.IsNullOrWhiteSpace(callback.ProviderKey))
        {
            return false;
        }

        lock (gate)
        {
            if (!TryGetValidTransactionLocked(callback.TransactionId, callback.Flow, out var transaction) ||
                transaction.Phase != ExternalAuthTransactionPhase.WaitingForProvider ||
                transaction.Provider != callback.Provider)
            {
                return false;
            }

            transaction.ProviderKey = callback.ProviderKey;
            transaction.Email = callback.Email;
            transaction.EmailVerified = callback.EmailVerified;
            transaction.HostedDomain = callback.HostedDomain;
            transaction.Phase = ExternalAuthTransactionPhase.WaitingForRegistrationConsent;

            return true;
        }
    }

    public bool TryGetRegistration(string transactionId, string flow, out ExternalRegistrationInfo registration)
    {
        registration = null;

        lock (gate)
        {
            if (!TryGetValidTransactionLocked(transactionId, flow, out var transaction) || transaction.Phase != ExternalAuthTransactionPhase.WaitingForRegistrationConsent)
            {
                return false;
            }

            registration = new ExternalRegistrationInfo
            {
                Provider = transaction.Provider,
                ProviderKey = transaction.ProviderKey,
                Email = transaction.Email,
                EmailVerified = transaction.EmailVerified,
                HostedDomain = transaction.HostedDomain
            };

            return true;
        }
    }

    public bool TryCreateEmailConfirmation(string transactionId, string flow, string email, out string browserToken, out string confirmationCode)
    {
        browserToken = null;
        confirmationCode = null;

        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        lock (gate)
        {
            if (!TryGetValidTransactionLocked(transactionId, flow, out var transaction) || transaction.Phase != ExternalAuthTransactionPhase.WaitingForRegistrationConsent)
            {
                return false;
            }

            var now = DateTime.UtcNow;

            foreach (var (key, pending) in emailConfirmations)
            {
                if (ShouldRemoveEmailConfirmation(pending, transaction, now))
                {
                    emailConfirmations.Remove(key);
                }
            }

            if (emailConfirmations.Count >= Capacity)
            {
                return false;
            }

            var registration = new ExternalRegistrationInfo
            {
                Provider = transaction.Provider,
                ProviderKey = transaction.ProviderKey,
                Email = email.Trim()
            };

            browserToken = GenerateToken();
            confirmationCode = GenerateToken();
            var codeHash = SHA256.HashData(Encoding.ASCII.GetBytes(confirmationCode));

            emailConfirmations.Add(browserToken, new ExternalEmailConfirmation
            {
                CodeHash = codeHash,
                Registration = registration,
                ExpiresAt = now.Add(EmailConfirmationLifetime)
            });

            externalLoginTransactions.Remove(transactionId);

            return true;
        }
    }

    public bool TryConsumeEmailConfirmation(string browserToken, string confirmationCode, out ExternalRegistrationInfo registration)
    {
        registration = null;

        if (!IsValidToken(browserToken) || !IsValidToken(confirmationCode))
        {
            return false;
        }

        lock (gate)
        {
            if (!emailConfirmations.TryGetValue(browserToken, out var pending))
            {
                return false;
            }

            if (pending.ExpiresAt <= DateTime.UtcNow)
            {
                emailConfirmations.Remove(browserToken);
                return false;
            }

            var codeHash = SHA256.HashData(Encoding.ASCII.GetBytes(confirmationCode));

            if (!CryptographicOperations.FixedTimeEquals(pending.CodeHash, codeHash))
            {
                return false;
            }

            emailConfirmations.Remove(browserToken);
            registration = pending.Registration;

            return true;
        }
    }

    public bool TryCancelRegistration(string transactionId, string flow)
    {
        lock (gate)
        {
            return TryGetValidTransactionLocked(transactionId, flow, out var transaction)
                && transaction.Phase == ExternalAuthTransactionPhase.WaitingForRegistrationConsent
                && externalLoginTransactions.Remove(transactionId);
        }
    }

    public bool TryBeginAccountCreation(string transactionId, string flow, string provider, ExternalAuthTransactionPhase expectedPhase)
    {
        if (expectedPhase != ExternalAuthTransactionPhase.WaitingForProvider && expectedPhase != ExternalAuthTransactionPhase.WaitingForRegistrationConsent)
        {
            return false;
        }

        lock (gate)
        {
            if (!TryGetValidTransactionLocked(transactionId, flow, out var transaction) || transaction.Phase != expectedPhase || !string.Equals(transaction.Provider, provider, StringComparison.Ordinal))
            {
                return false;
            }

            transaction.Phase = ExternalAuthTransactionPhase.CreatingAccount;

            return true;
        }
    }

    public bool TryFinishAccountCreation(string transactionId, string flow, int userId, string securityStamp)
    {
        if (userId <= 0 || string.IsNullOrWhiteSpace(securityStamp))
        {
            return false;
        }

        lock (gate)
        {
            if (!TryGetValidTransactionLocked(transactionId, flow, out var transaction) || transaction.Phase != ExternalAuthTransactionPhase.CreatingAccount)
            {
                return false;
            }

            transaction.UserId = userId;
            transaction.SecurityStamp = securityStamp;
            transaction.Phase = ExternalAuthTransactionPhase.ReadyToAuthorize;

            return true;
        }
    }

    public bool TryResumeExternalAuthorization(ExternalCallbackData callback, out OpenIddictRequest originalRequest, out ExternalAuthorizationResult authorization)
    {
        originalRequest = null;
        authorization = null;

        if (callback is null || string.IsNullOrWhiteSpace(callback.ProviderKey))
        {
            return false;
        }

        lock (gate)
        {
            if (!TryGetValidTransactionLocked(callback.TransactionId, callback.Flow, out var transaction) ||
                transaction.Phase != ExternalAuthTransactionPhase.ReadyToAuthorize ||
                transaction.Provider != callback.Provider ||
                !transaction.UserId.HasValue)
            {
                return false;
            }

            externalLoginTransactions.Remove(callback.TransactionId);
            originalRequest = new OpenIddictRequest();

            foreach (var parameter in transaction.Parameters)
            {
                originalRequest.SetParameter(parameter.Key, parameter.Value);
            }

            authorization = new ExternalAuthorizationResult
            {
                UserId = transaction.UserId.Value,
                SecurityStamp = transaction.SecurityStamp,
                Provider = transaction.Provider,
                ProviderKey = callback.ProviderKey
            };

            return true;
        }
    }

    public bool TryRemoveTransaction(string transactionId, string flow)
    {
        lock (gate)
        {
            return TryGetValidTransactionLocked(transactionId, flow, out _) && externalLoginTransactions.Remove(transactionId);
        }
    }

    private bool TryGetValidTransactionLocked(string transactionId, string flow, out ExternalAuthTransaction transaction)
    {
        transaction = null;

        if (!IsValidToken(transactionId) || !IsValidToken(flow))
        {
            return false;
        }

        if (!externalLoginTransactions.TryGetValue(transactionId, out var found) || !string.Equals(found.Flow, flow, StringComparison.Ordinal))
        {
            return false;
        }

        if (found.Purpose != AuthTransactionPurpose.ExternalLogin || found.ExpiresAt <= DateTime.UtcNow)
        {
            externalLoginTransactions.Remove(transactionId);
            return false;
        }

        transaction = found;
        return true;
    }

    private static bool ShouldRemoveEmailConfirmation(ExternalEmailConfirmation pending, ExternalAuthTransaction transaction, DateTime now)
    {
        if (pending.ExpiresAt <= now)
        {
            return true;
        }

        return pending.Registration.Provider == transaction.Provider && pending.Registration.ProviderKey == transaction.ProviderKey;
    }

    private void RemoveExpiredTransactionsLocked(DateTime now)
    {
        foreach (var key in externalLoginTransactions.Where(entry => entry.Value.ExpiresAt <= now).Select(entry => entry.Key).ToArray())
        {
            externalLoginTransactions.Remove(key);
        }
    }

    private static string GenerateToken()
    {
        return WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
    }

    private static bool IsValidToken(string value)
    {
        return value is not null && value.Length == TokenLength;
    }
}
