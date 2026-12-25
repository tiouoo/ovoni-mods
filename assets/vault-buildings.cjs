// Run with node assets/vault-buildings.cjs. Reuse the vault's five single-frame KAnim symbols.
const fs = require('node:fs');
const path = require('node:path');
const sharp = require('sharp');

function file(name, suffix) {
    const id = 'ovonidimensionalvault' + name;
    return path.join(__dirname, '../src/Mods/dimensional-vault/anim/assets', id, id + '_' + suffix);
}

// The menu uses a quarter of the symbol's bounding box. Leave placement and world frames alone.
function setIcon(build, anim, width, height) {
    const ui = 20 + build.readInt32LE(16);
    if (build.toString('ascii', 0, 4) !== 'BILD' || build.readInt32LE(4) !== 10 ||
        anim.toString('ascii', 24, 26) !== 'ui' || build.readInt32LE(ui) !== anim.readInt32LE(26))
        throw Error('Unexpected KAnim layout');
    build.writeFloatLE(width, ui + 40);
    build.writeFloatLE(height, ui + 44);
    anim.writeFloatLE(width, 46);
    anim.writeFloatLE(height, 50);
}

async function main() {
    for (const station of ['solidin', 'solidout', 'gasdeposit', 'gaswithdraw', 'liquiddeposit', 'liquidwithdraw']) {
        const build = fs.readFileSync(file(station, 'build.bytes'));
        const anim = fs.readFileSync(file(station, 'anim.bytes'));
        setIcon(build, anim, 80, 160);
        fs.writeFileSync(file(station, 'build.bytes'), build);
        fs.writeFileSync(file(station, 'anim.bytes'), anim);
    }

    const svg = fs.readFileSync(path.join(__dirname, 'vault-sensor.svg'), 'utf8');
    const off = svg.replace('#66f8ae', '#ff625c')
        .replace('M115 145l58-45-35 56z', 'M141 145L83 100l35 56z');
    const frame = art => sharp(Buffer.from(art), { density: 288 }).resize(344).png().toBuffer();
    fs.mkdirSync(path.dirname(file('sensor', '0.png')), { recursive: true });
    await sharp({ create: { width: 688, height: 344, channels: 4, background: '#00000000' } })
        .composite([{ input: await frame(svg), left: 0, top: 0 }, { input: await frame(off), left: 344, top: 0 }])
        .png().toFile(file('sensor', '0.png'));

    const build = fs.readFileSync(file('powerin', 'build.bytes'));
    const anim = fs.readFileSync(file('powerin', 'anim.bytes'));
    const name = Buffer.from('ovonidimensionalvaultsensor');
    const symbols = 20 + build.readInt32LE(16);
    build.writeInt32LE(name.length, 16);
    const sensor = Buffer.concat([build.subarray(0, 20), name, build.subarray(symbols)]);
    setIcon(sensor, anim, 160, 160);
    // ui, place, off, idle, on. The right-hand sprite has a red light and a low needle.
    for (const [i, red] of [false, false, true, true, false].entries()) {
        const uv = 20 + name.length + i * 64 + 48;
        sensor.writeFloatLE(red ? 0.5 : 0, uv);
        sensor.writeFloatLE(red ? 1 : 0.5, uv + 8);
    }
    fs.writeFileSync(file('sensor', 'build.bytes'), sensor);
    fs.writeFileSync(file('sensor', 'anim.bytes'), anim);
}

main().catch(error => {
    console.error(error);
    process.exitCode = 1;
});
