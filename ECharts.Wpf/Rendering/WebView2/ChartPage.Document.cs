namespace ECharts.Wpf;

internal sealed partial class ChartPage
{
    /// <summary>Builds the self-contained browser document and its message handlers.</summary>
    private string BuildPage() => $$"""
        <!doctype html>
        <html>
        <head>
        <meta charset="utf-8">
        <style>
            html, body { margin: 0; }
            html { color-scheme: light; background: var(--echarts-background, var(--echarts-default-background, white)); }
            body.dashboard { overflow-y: scroll; }
            body.dashboard main { display: flex; flex-direction: column; gap: 10px; padding: 0 20px 10px; }
            body.dashboard main > div { max-width: 100%; }
            body.single, body.single main { width: 100vw; height: 100vh; overflow: hidden; }
            body.single main > div { width: 100%; height: 100%; }
        </style>
        </head>
        <body class="{{(fillViewport ? "single" : "dashboard")}}">
        <main></main>
        <script>
        {{BrowserLibrary.Script}}
        const main = document.querySelector('main');
        const charts = new Map();
        const virtualize = {{(virtualize ? "true" : "false")}};
        const visibility = virtualize ? new IntersectionObserver(records => {
            for (const record of records) {
                const id = Number(record.target.id.slice(6));
                const entry = charts.get(id);
                const visible = record.intersectionRatio > 0;
                if (!entry || entry.visible === visible) continue;
                entry.visible = visible;
                entry.generation++;
                if (!entry.visible && entry.chart) {
                    entry.zoomState = [];
                    entry.chart.getModel()?.eachComponent('dataZoom', zoom => {
                        const [start, end] = zoom.getPercentRange() ?? [];
                        entry.zoomState.push({ id: zoom.id, start, end });
                    });
                    entry.chart.dispose();
                    entry.chart = null;
                    entry.optionKeys = [];
                }
                chrome.webview.postMessage('visible:' + id + ':' + (entry.visible ? '1' : '0') + ':' + entry.generation);
            }
        }) : null;
        window.chartRenderTimes = {};
        const pendingResize = new Set();
        let resizeFrame = 0;
        const observer = new ResizeObserver(entries => {
            for (const entry of entries) pendingResize.add(entry.target);
            if (!resizeFrame) resizeFrame = requestAnimationFrame(() => {
                resizeFrame = 0;
                for (const element of pendingResize) {
                    charts.get(Number(element.id.slice(6)))?.requestViewport();
                    const chart = echarts.getInstanceByDom(element);
                    if (chart && (chart.getWidth() !== element.clientWidth || chart.getHeight() !== element.clientHeight))
                        chart.resize();
                }
                pendingResize.clear();
            });
        });

        function upsert(item) {
            let entry = charts.get(item.id);
            if (!entry) {
                const element = document.createElement('div');
                element.id = 'chart-' + item.id;
                if (item.key !== null) element.dataset.chartKey = item.key;
                main.append(element);
                size(element, item);
                entry = { element, chart: null, visible: !virtualize, generation: 0, optionKeys: [] };
                charts.set(item.id, entry);
                observer.observe(element);
                visibility?.observe(element);
                attachViewport(entry, item.id);
            } else {
                size(entry.element, item);
            }
            entry.viewport = item.viewport;
            entry.zoom = item.zoom;
            if (!entry.zoom) { entry.start = 0; entry.end = 1; }
            if (!entry.visible || item.generation !== entry.generation) return entry;
            if (!entry.chart) {
                if (!item.option) return entry;
                entry.chart = echarts.init(entry.element);
                entry.chart.on('rendered', () => {
                    window.chartRenderTimes[entry.element.id] ??= Date.now();
                    if (virtualize) markPresented();
                });
                if (entry.zoomState && item.option.dataZoom) {
                    const zooms = Array.isArray(item.option.dataZoom) ? item.option.dataZoom : [item.option.dataZoom];
                    item.option.dataZoom = zooms.map((zoom, index) => {
                        const saved = zoom.id == null ? entry.zoomState[index] :
                            entry.zoomState.find(state => state.id === zoom.id);
                        if (!saved || saved.start == null || saved.end == null) return zoom;
                        const { startValue, endValue, ...options } = zoom;
                        return { ...options, start: saved.start, end: saved.end };
                    });
                }
                entry.zoomState = null;
            }
            entry.requestViewport();
            if (item.option) {
                const removedKeys = entry.optionKeys.some(key => !Object.hasOwn(item.option, key));
                entry.chart.setOption(item.option, removedKeys
                    ? { notMerge: true }
                    : { replaceMerge: ['series', 'xAxis', 'yAxis', 'legend', 'grid', 'dataset'] });
                entry.optionKeys = Object.keys(item.option);
            } else if (item.edits || item.replacements) {
                try {
                    applyEdits(entry.chart, item.edits, item.replacements);
                } catch {
                    chrome.webview.postMessage('resync:' + item.id);
                }
            } else if (item.seriesData) {
                const model = entry.chart.getModel();
                const series = item.seriesData.map(patch => {
                    const current = model?.getSeriesByIndex(patch.index);
                    return current && { id: current.id, data: patch.data };
                });
                if (series.every(Boolean)) {
                    const patch = { series };
                    if (item.categoryData) patch[item.categoryData.axis] = { data: item.categoryData.labels };
                    entry.chart.setOption(patch);
                }
                else chrome.webview.postMessage('resync:' + item.id);
            }
            return entry;
        }

        function attachViewport(entry, id) {
            entry.start = 0;
            entry.end = 1;
            let previous = '';
            let frame = 0;
            entry.requestViewport = () => {
                if (!entry.viewport) { previous = ''; return; }
                if (frame) return;
                frame = requestAnimationFrame(() => {
                    frame = 0;
                    if (!entry.viewport || !entry.visible || !entry.element.isConnected) return;
                    const message = 'viewport:' + id + ':' + entry.start + ':' + entry.end + ':' + entry.element.clientWidth;
                    if (message !== previous) chrome.webview.postMessage(message);
                    previous = message;
                });
            };
            entry.element.addEventListener('wheel', event => {
                if (!entry.zoom || (!event.ctrlKey && !event.shiftKey)) return;
                event.preventDefault();
                const span = entry.end - entry.start;
                const rect = entry.element.getBoundingClientRect();
                const horizontal = entry.chart?.getModel()?.getComponent('yAxis')?.option.type === 'category';
                const position = horizontal ? (rect.bottom - event.clientY) / Math.max(1, rect.height)
                    : (event.clientX - rect.left) / Math.max(1, rect.width);
                const fraction = Math.max(0, Math.min(1, position));
                const size = event.shiftKey ? span : Math.max(0.000000001, Math.min(1, span * (event.deltaY < 0 ? 0.5 : 2)));
                const offset = event.shiftKey ? Math.sign(event.deltaY) * span * 0.25 : (span - size) * fraction;
                entry.start = Math.max(0, Math.min(1 - size, entry.start + offset));
                entry.end = Math.min(1, entry.start + size);
                entry.requestViewport();
            }, { passive: false });
            entry.element.addEventListener('dblclick', () => {
                if (!entry.zoom) return;
                entry.start = 0;
                entry.end = 1;
                entry.requestViewport();
            });
        }

        function applyEdits(chart, edits, replacements) {
            const model = chart.getModel();
            const series = model.getSeriesByIndex(0);
            const pie = series.subType === 'pie';
            const axis = !pie && (model.getComponent('xAxis').option.type === 'category' ? 'xAxis' : 'yAxis');
            const data = series.option.data.slice();
            const labels = axis && edits && model.getComponent(axis).option.data.slice();
            function apply(array, edit, value) {
                const i = edit.Index;
                if (i < 0 || i + edit.Remove > array.length) throw Error('Invalid index');
                if (edit.From !== null) {
                    if (edit.From >= array.length || i >= array.length) throw Error('Invalid move');
                    array.splice(i, 0, array.splice(edit.From, 1)[0]);
                } else if (!edit.Item) array.splice(i, 1);
                else if (edit.Remove) array[i] = value;
                else array.splice(i, 0, value);
            }
            for (const [index, value] of replacements ?? []) {
                if (index >= data.length) throw Error('Invalid replacement');
                data[index] = pie ? { ...data[index], value } : value;
            }
            for (const edit of edits ?? []) {
                const point = edit.Item;
                apply(data, edit, pie && point ? { name: point.Name, value: point.Value } : point?.Value);
                if (labels) apply(labels, edit, point?.Name);
            }
            const patch = { series: [{ id: series.id, data }] };
            if (labels) patch[axis] = { data: labels };
            chart.setOption(patch);
        }

        function size(element, item) {
            if (document.body.classList.contains('single')) return;
            element.style.width = item.width + 'px';
            element.style.height = item.height + 'px';
        }

        function remove(id, entry) {
            observer.unobserve(entry.element);
            visibility?.unobserve(entry.element);
            pendingResize.delete(entry.element);
            entry.chart?.dispose();
            entry.element.remove();
            delete window.chartRenderTimes[entry.element.id];
            charts.delete(id);
        }

        function sync(items) {
            const ids = new Set(items.map(item => item.id));
            for (const [id, entry] of charts)
                if (!ids.has(id)) remove(id, entry);
            let cursor = main.firstElementChild;
            for (const item of items) {
                const { element } = upsert(item);
                if (element !== cursor) main.insertBefore(element, cursor);
                cursor = element.nextElementSibling;
            }
        }

        let firstFramePending = {{(useComposition ? "true" : "false")}};
        function markPresented() {
            if (!firstFramePending) return;
            firstFramePending = false;
            requestAnimationFrame(() => requestAnimationFrame(() => chrome.webview.postMessage('presented')));
        }
        let lastFrame = -Infinity;
        let backgroundRevision = 0;
        chrome.webview.addEventListener('message', ({ data }) => {
            if (data.type === 'background') {
                const revision = ++backgroundRevision;
                const apply = () => {
                    if (revision !== backgroundRevision) return;
                    const style = document.documentElement.style;
                    if (data.css === null) style.removeProperty('--echarts-background');
                    else style.setProperty('--echarts-background', data.css);
                };
                if (data.image) {
                    const image = new Image();
                    image.src = data.image;
                    image.decode().then(apply, apply);
                } else {
                    apply();
                }
            }
            if (data.type === 'background') return;
            const render = now => {
                if (data.fps && now - lastFrame + 0.5 < 1000 / data.fps) {
                    requestAnimationFrame(render);
                    return;
                }
                lastFrame = now;
                try {
                    if (data.type === 'items') {
                        sync(data.items);
                        if (!virtualize || data.items.length === 0) markPresented();
                    } else {
                        for (const item of data.items) upsert(item);
                    }
                } finally {
                    // Acknowledge only at the next frame. At most one batch crosses the bridge at a time.
                    requestAnimationFrame(() => chrome.webview.postMessage('frame'));
                }
            };
            render(performance.now());
        });
        addEventListener('pagehide', () => {
            observer.disconnect();
            visibility?.disconnect();
            cancelAnimationFrame(resizeFrame);
            for (const [id, entry] of charts) remove(id, entry);
        });
        chrome.webview.postMessage('ready');
        </script>
        </body>
        </html>
        """;
}
