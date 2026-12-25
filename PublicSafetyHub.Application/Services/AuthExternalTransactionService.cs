using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;
using OpenIddict.Abstractions;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Application.Services;

public sealed class AuthExternalTransactionService : IAuthExternalTransactionService
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);
    private const int Capacity = 4096;
    private const int TokenLength = 43;
    private readonly Lock gate = new();
    private readonly Dictionary<string, ExternalAuthTransaction> transactions = new(StringComparer.Ordinal);

    public ExternalAuthTransactionTicket CreateTransaction(OpenIddictRequest request, AuthTransactionPurpose purpose, string provider)
    {
        if (purpose == AuthTransactionPurpose.LocalAuthorization || string.IsNullOrWhiteSpace(provider))
        {
            return null;
        }

        var parameters = request.GetParameters().ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal);

        lock (gate)
        {
            var now = DateTime.UtcNow;
            RemoveExpiredTransactionsLocked(now);

            if (transactions.Count >= Capacity)
            {
                return null;
            }

            var transactionId = GenerateToken();
            var flow = GenerateToken();
            var expiresAt = now.Add(Lifetime);

            transactions.Add(transactionId, new ExternalAuthTransaction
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

    public bool TryMoveToRegistrationConsent(string transactionId, string flow, string provider, string providerKey, string email, bool emailVerified, string hostedDomain)
    {
        if (string.IsNullOrWhiteSpace(providerKey))
        {
            return false;
        }

        lock (gate)
        {
            if (!TryGetValidTransactionLocked(transactionId, flow, out var transaction) || transaction.Phase != ExternalAuthTransactionPhase.WaitingForProvider || !string.Equals(transaction.Provider, provider, StringComparison.Ordinal))
            {
                return false;
            }

            transaction.ProviderKey = providerKey;
            transaction.Email = email;
            transaction.EmailVerified = emailVerified;
            transaction.HostedDomain = hostedDomain;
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

    public bool TryCompleteRegistration(string transactionId, string flow, int userId, string securityStamp)
    {
        if (userId <= 0 || string.IsNullOrWhiteSpace(securityStamp))
        {
            return false;
        }

        lock (gate)
        {
            if (!TryGetValidTransactionLocked(transactionId, flow, out var transaction) || transaction.Phase != ExternalAuthTransactionPhase.WaitingForRegistrationConsent)
            {
                return false;
            }

            transaction.UserId = userId;
            transaction.SecurityStamp = securityStamp;
            transaction.Phase = ExternalAuthTransactionPhase.ReadyToAuthorize;

            return true;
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

    public bool TryConsumeReadyAuthorization(string transactionId, string flow, out OpenIddictRequest request, out int userId, out string securityStamp, out string provider)
    {
        request = null;
        userId = 0;
        securityStamp = null;
        provider = null;

        lock (gate)
        {
            if (!TryGetValidTransactionLocked(transactionId, flow, out var transaction) || transaction.Phase != ExternalAuthTransactionPhase.ReadyToAuthorize || !transaction.UserId.HasValue)
            {
                return false;
            }

            transactions.Remove(transactionId);
            request = new OpenIddictRequest();

            foreach (var parameter in transaction.Parameters)
            {
                request.SetParameter(parameter.Key, parameter.Value);
            }

            userId = transaction.UserId.Value;
            securityStamp = transaction.SecurityStamp;
            provider = transaction.Provider;

            return true;
        }
    }

    public bool TryRemoveTransaction(string transactionId, string flow = null)
    {
        if (!IsValidToken(transactionId))
        {
            return false;
        }

        lock (gate)
        {
            if (!transactions.TryGetValue(transactionId, out var transaction))
            {
                return false;
            }

            if (flow is not null && !string.Equals(transaction.Flow, flow, StringComparison.Ordinal))
            {
                return false;
            }

            return transactions.Remove(transactionId);
        }
    }

    private bool TryGetValidTransactionLocked(string transactionId, string flow, out ExternalAuthTransaction transaction)
    {
        transaction = null;

        if (!IsValidToken(transactionId) || !IsValidToken(flow))
        {
            return false;
        }

        if (!transactions.TryGetValue(transactionId, out var found) || !string.Equals(found.Flow, flow, StringComparison.Ordinal))
        {
            return false;
        }

        if (found.ExpiresAt <= DateTime.UtcNow)
        {
            transactions.Remove(transactionId);
            return false;
        }

        transaction = found;
        return true;
    }

    private void RemoveExpiredTransactionsLocked(DateTime now)
    {
        foreach (var key in transactions.Where(entry => entry.Value.ExpiresAt <= now).Select(entry => entry.Key).ToArray())
        {
            transactions.Remove(key);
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
