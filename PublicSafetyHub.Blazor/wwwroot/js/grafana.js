const maxQueueSize = 30;
const faroVersion = "2.18.0";

let allowed = false;
let loading;
let faro;
let httpInstruments;
let pendingItems = [];

function loadScript(name) {
    return new Promise((resolve, reject) => {
        const script = document.createElement("script");
        script.src = `https://unpkg.com/@grafana/${name}@${faroVersion}/dist/bundle/${name}.iife.js`;
        script.referrerPolicy = "no-referrer";
        script.onload = () => resolve();
        script.onerror = () => {
            script.remove();
            reject(new Error("Faro script unavailable"));
        };
        document.head.appendChild(script);
    });
}

function stripUrlQuery(url) {
    if (!url || !URL.canParse(url, location.origin)) {
        return url;
    }

    const parsed = new URL(url, location.origin);
    return `${parsed.origin}${parsed.pathname}`;
}

function requestName(attributes) {
    const method = attributes.find(({ key }) => key === "http.request.method" || key === "http.method")?.value.stringValue;
    const url = attributes.find(({ key }) => key === "url.full" || key === "http.url")?.value.stringValue;
    const verb = /^(GET|HEAD|POST|PUT|PATCH|DELETE|OPTIONS)$/.test(method) ? method : "HTTP";
    if (!url || !URL.canParse(url, location.origin)) {
        return verb;
    }

    const { origin, pathname } = new URL(url, location.origin);
    if (origin !== location.origin || !/^\/(api\/v\d+(?:\.\d+)?\/|connect\/|signin-[a-z0-9-]+$)/i.test(pathname)) {
        return verb;
    }

    const route = pathname.replace(/\/(?:\d+|[\da-f]{8}-(?:[\da-f]{4}-){3}[\da-f]{12})(?=\/|$)/gi, "/{id}");
    return `${verb} ${route}`;
}

function sanitizeTrace(payload, appName) {
    for (const resource of payload.resourceSpans) {
        resource.resource.attributes = [{ key: "service.name", value: { stringValue: appName } }];
        for (const scope of resource.scopeSpans) {
            for (const span of scope.spans) {
                const attributes = span.attributes ?? [];
                span.name = requestName(attributes);
                span.attributes = attributes.filter(({ key }) =>
                    key === "http.status_code" || key === "http.response.status_code");
                span.events = [];
                span.links = [];
                if (span.status) {
                    delete span.status.message;
                }
            }
        }
    }

    return payload;
}

function beforeSend(item) {
    if (!allowed) {
        return null;
    }

    if (item.meta?.page?.url) {
        item.meta.page.url = stripUrlQuery(item.meta.page.url);
    }

    if (item.type === "trace") {
        item.payload = sanitizeTrace(item.payload, item.meta?.app?.name);
    }

    return item;
}

function clearFaroStorage() {
    for (const storage of [window.sessionStorage, window.localStorage]) {
        try {
            const keysToRemove = [];
            for (let i = 0; i < storage.length; i++) {
                const key = storage.key(i);
                if (key && /^faro[._-]/i.test(key)) {
                    keysToRemove.push(key);
                }
            }

            for (const key of keysToRemove) {
                storage.removeItem(key);
            }
        } catch {
        }
    }
}

function sendItem(entry) {
    if (!faro || !allowed) {
        return;
    }

    if (entry.kind === "event") {
        faro.api.pushEvent(entry.name, entry.attributes);
    } else if (entry.kind === "error") {
        faro.api.pushError(entry.error, { type: entry.type, context: entry.context });
    } else if (entry.kind === "log") {
        faro.api.pushLog([entry.message], { level: entry.level, context: entry.attributes });
    }
}

function enqueue(entry) {
    if (!allowed) {
        return;
    }

    if (faro) {
        sendItem(entry);
        return;
    }

    if (pendingItems.length < maxQueueSize) {
        pendingItems.push(entry);
    }
}

function flushQueue() {
    if (!allowed || !faro || pendingItems.length === 0) {
        return;
    }

    const items = pendingItems;
    pendingItems = [];
    for (const entry of items) {
        sendItem(entry);
    }
}

async function initialize(options) {
    if (!window.GrafanaFaroWebSdk) {
        await loadScript("faro-web-sdk");
    }

    if (!allowed) {
        pendingItems = [];
        return;
    }

    const sdk = window.GrafanaFaroWebSdk;
    faro ??= sdk.initializeFaro({
        url: options.url,
        app: options.app,
        sessionTracking: {
            enabled: true,
            persistent: false
        },
        batching: { enabled: false },
        instrumentations: [
            new sdk.ErrorsInstrumentation(),
            new sdk.WebVitalsInstrumentation(),
            new sdk.SessionInstrumentation()
        ],
        beforeSend
    });

    flushQueue();

    if (!options.tracingEnabled || httpInstruments) {
        return;
    }

    if (!window.GrafanaFaroWebTracing) {
        await loadScript("faro-web-tracing");
    }

    if (!allowed) {
        return;
    }

    const tracing = window.GrafanaFaroWebTracing;
    const origin = location.origin.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
    const ignoreUrls = [new RegExp(`^(?!${origin}/)`)];
    const instruments = tracing.getDefaultOTELInstrumentations({ ignoreUrls });
    faro.instrumentations.add(new tracing.TracingInstrumentation({ instrumentations: instruments }));
    httpInstruments = instruments;
}

export function start(options) {
    if (!allowed) {
        allowed = true;
        faro?.unpause();
        httpInstruments?.forEach(instrument => instrument.enable());
        flushQueue();
    }

    if (faro && (!options.tracingEnabled || httpInstruments)) {
        return;
    }

    loading ??= initialize(options)
        .catch(() => {
            pendingItems = [];
            console.warn("Grafana Faro could not be loaded.");
        })
        .finally(() => { loading = null; });
}

export function pushEvent(name, attributes) {
    if (!allowed || !name) {
        return;
    }

    enqueue({ kind: "event", name, attributes: attributes ?? {} });
}

export function pushError(type, phase, reason) {
    if (!allowed || !type) {
        return;
    }

    const context = {
        displayMode: window.matchMedia("(display-mode: standalone)").matches ? "standalone" : "browser"
    };

    if (phase) {
        context.phase = phase;
    }
    if (reason) {
        context.reason = reason;
    }

    const error = new Error(reason ?? phase ?? type);
    error.name = type;

    enqueue({ kind: "error", type, error, context });
}

export function pushLog(level, message, attributes) {
    if (!allowed || !message) {
        return;
    }

    enqueue({ kind: "log", level: level ?? "info", message, attributes: attributes ?? {} });
}

export function stop() {
    allowed = false;
    pendingItems = [];
    faro?.pause();
    httpInstruments?.forEach(instrument => instrument.disable());
    clearFaroStorage();
}
