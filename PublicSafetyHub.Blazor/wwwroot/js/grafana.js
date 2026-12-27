const sdkVersion = "2.12.1";
const integrity = {
    "faro-web-sdk": "sha384-l6Jzfv+lACs+s0S3b/ZzFKwCcMSqlSIAZHSVmK7zGeHg62sjKQgKJFnTYmkqLNBr",
    "faro-web-tracing": "sha384-GYXsSpSw1wyk0NGU1Sr3ueuCEPoOJRkS9l2BMVi8U57POeJm+PgV9e8pFRufOoBs"
};

let allowed = false;
let loading;
let faro;
let httpInstruments;

function loadScript(name) {
    return new Promise((resolve, reject) => {
        const script = document.createElement("script");
        script.src = `https://unpkg.com/@grafana/${name}@${sdkVersion}/dist/bundle/${name}.iife.js`;
        script.integrity = integrity[name];
        script.crossOrigin = "anonymous";
        script.referrerPolicy = "no-referrer";
        script.onload = () => resolve();
        script.onerror = () => {
            script.remove();
            reject(new Error("Faro script unavailable"));
        };
        document.head.appendChild(script);
    });
}

function requestName(attributes) {
    const method = attributes.find(({ key }) => key === "http.request.method" || key === "http.method")?.value.stringValue;
    const url = attributes.find(({ key }) => key === "url.full" || key === "http.url")?.value.stringValue;
    const verb = /^(GET|HEAD|POST|PUT|PATCH|DELETE|OPTIONS)$/.test(method) ? method : "HTTP";
    if (!url || !URL.canParse(url, location.origin)) {
        return verb;
    }

    const { origin, pathname } = new URL(url, location.origin);
    if (origin !== location.origin || !/^\/(api\/v\d+(?:\.\d+)?\/|connect\/|signin-google$)/i.test(pathname)) {
        return verb;
    }

    const route = pathname.replace(/\/(?:\d+|[\da-f]{8}-(?:[\da-f]{4}-){3}[\da-f]{12})(?=\/|$)/gi, "/{id}");
    return `${verb} ${route}`;
}

function beforeSend(item) {
    if (!allowed) {
        return null;
    }

    const meta = { app: item.meta.app };
    if (item.type === "measurement") {
        const { type, values, timestamp } = item.payload;
        const numbers = Object.entries(values).filter(([, value]) => Number.isFinite(value));
        return { type: item.type, meta, payload: { type, values: Object.fromEntries(numbers), timestamp } };
    }

    if (item.type !== "trace") {
        return null;
    }

    for (const resource of item.payload.resourceSpans) {
        resource.resource.attributes = [{ key: "service.name", value: { stringValue: meta.app.name } }];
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

    return { type: item.type, meta, payload: item.payload };
}

async function initialize(options) {
    if (!window.GrafanaFaroWebSdk) {
        await loadScript("faro-web-sdk");
    }

    if (!allowed) {
        return;
    }

    const sdk = window.GrafanaFaroWebSdk;
    faro ??= sdk.initializeFaro({
        url: options.url,
        app: options.app,
        sessionTracking: { enabled: false },
        batching: { enabled: false },
        instrumentations: [new sdk.WebVitalsInstrumentation()],
        beforeSend
    });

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
    }

    loading ??= initialize(options)
        .catch(() => console.warn("Grafana Faro could not be loaded."))
        .finally(() => { loading = null; });
}

export function stop() {
    allowed = false;
    faro?.pause();
    httpInstruments?.forEach(instrument => instrument.disable());
}
