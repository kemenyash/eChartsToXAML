const { spawn } = require('node:child_process');
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const exe = path.join(__dirname, 'bin/Release/net11.0-windows/Tests.exe');
const folder = fs.mkdtempSync(path.join(__dirname, 'obj/chart-benchmark-'));
const trials = Number(process.argv[2] || 3);

async function run(mode, trial) {
    const label = mode + '-' + trial;
    const output = path.join(folder, label + '.json');
    const args = ['--benchmark', output];
    if (mode === 'individual') args.push('--individual-webviews');
    const app = spawn(exe, args, {
        env: {
            ...process.env,
            WEBVIEW2_USER_DATA_FOLDER: path.join(folder, label)
        }
    });
    const code = await new Promise((resolve, reject) => {
        app.on('error', reject);
        app.on('exit', resolve);
        const watchdog = setTimeout(() => app.kill(), 70000);
        app.once('exit', () => clearTimeout(watchdog));
    });
    const result = fs.existsSync(output) ? fs.readFileSync(output, 'utf8') : '';
    if (code !== 0) throw new Error(label + ' exited ' + code + '\n' + result);
    const values = JSON.parse(result);
    assert.equal(values.Mode, mode);
    assert.equal(values.BindingUpdatesVerified, mode === 'shared' ? 12 : 4);
    const { Series, Layout, ...metrics } = values;
    console.log(JSON.stringify({ trial, ...metrics }));
    return values;
}

(async () => {
    console.log(folder);
    for (let trial = 1; trial <= trials; trial++) {
        const modes = trial % 2 ? ['individual', 'shared'] : ['shared', 'individual'];
        const first = await run(modes[0], trial);
        const second = await run(modes[1], trial);
        assert.deepEqual(first.Series, second.Series);
        assert.deepEqual(first.Layout, second.Layout);
        assert.equal(first.Runtime, second.Runtime);
    }
})().catch(error => {
    console.error(error);
    process.exitCode = 1;
});
