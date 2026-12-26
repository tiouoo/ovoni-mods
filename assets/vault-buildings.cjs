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

function renameBuild(template, name) {
    const build = fs.readFileSync(file(template, 'build.bytes'));
    const id = Buffer.from('ovonidimensionalvault' + name);
    const symbols = 20 + build.readInt32LE(16);
    build.writeInt32LE(id.length, 16);
    return Buffer.concat([build.subarray(0, 20), id, build.subarray(symbols)]);
}

// Use the station's actual crate and arrow inside the same casing as the power ports.
async function railFrames(direction) {
    const station = file('solid' + direction, '0.png');
    const mask = (d, fill, stroke = 'none') => Buffer.from(
        `<svg xmlns="http://www.w3.org/2000/svg" width="344" height="344"><path d="${d}" fill="${fill}" stroke="${stroke}" stroke-width="10" stroke-linejoin="round"/></svg>`);
    const window = 'M113 68H231L279 116V229L231 277H113L66 230V115Z';
    const crate = 'M92 135L172 101L252 135V230L174 268L92 230Z';
    const arrow = direction === 'in'
        ? 'M136 124H208V179H247Q256 179 249 188L177 265Q173 270 168 265L95 188Q87 179 98 179H136Z'
        : 'M136 267H208V212H247Q256 212 249 203L177 126Q173 121 168 126L95 203Q87 212 98 212H136Z';
    const cut = async (top, d) => sharp(station).extract({ left: 0, top, width: 344, height: 344 })
        .composite([{ input: mask(d, 'white'), blend: 'dest-in' }]).png().toBuffer();
    const panel = await sharp(station).extract({ left: 125, top: 96, width: 88, height: 26 })
        .resize(172, 86, { fit: 'fill' }).extend({ left: 86, right: 86, top: 129, bottom: 129, extendWith: 'mirror' })
        .composite([{ input: mask(window, 'white'), blend: 'dest-in' }]).png().toBuffer();
    const layers = [{ input: panel, left: 0, top: 0 },
        { input: mask(window, 'white'), left: 344, top: 0, blend: 'dest-out' }];
    for (const [top, path, y, height, left, offset, width, outline] of [
        [184, crate, 95, 180, 70, 133, 136, 'M97 140L173 172L247 140M173 172V260'],
        [0, arrow, 118, 156, 133, 75, 144, '']
    ]) {
        const crop = input => sharp(input).extract({ left: 86, top: y, width: 172, height }).resize(width).png().toBuffer();
        layers.push({ input: await crop(await cut(top, path)), left, top: offset });
        layers.push({ input: await crop(mask(path, 'white')), left: 344 + left, top: offset, blend: 'dest-out' });
        layers.push({ input: await crop(mask(path + outline, 'none', 'white')), left: 344 + left, top: offset });
    }
    return sharp(file('powerin', '0.png')).composite(layers).png().toFile(file('rail' + direction, '0.png'));
}

// Keep the same metal case as the power ports. Only the illuminated insert changes.
async function radboltFrames(name) {
    const collector = name === 'radboltcollector';
    const receiver = name === 'radboltreceiver';
    const frame = async active => {
        const light = active ? '#daff62' : '#838276';
        const arrow = active ? receiver ? '#8affd1' : '#ffbc63' : '#96919d';
        const art = `<svg xmlns="http://www.w3.org/2000/svg" width="344" height="344" viewBox="0 0 344 344">
            <path fill="#242333" d="M113 68H231L279 116V229L231 277H113L66 230V115Z"/>
            <g fill="${light}" transform="translate(172 ${collector ? 172 : 211}) scale(${collector ? 1 : .67})">
                ${[0,120,240].map(a => `<path transform="rotate(${a})" d="M-14 24L-45 78Q0 104 45 78L14 24Q0 32-14 24Z"/>`).join('')}
                <circle r="17"/>
            </g>
            ${collector ? '' : `<path fill="${arrow}" stroke="#171523" stroke-width="9" stroke-linejoin="round"
                transform="rotate(${receiver ? 180 : 0} 172 115)" d="M172 70L244 125H204V159H140V125H100Z"/>`}
            <rect x="121" y="26" width="102" height="15" rx="6" fill="${active ? light : '#ff695e'}"/>
        </svg>`;
        return sharp(file('powerin', '0.png')).extract({ left: 0, top: 0, width: 344, height: 344 })
            .composite([{ input: Buffer.from(art) }]).png().toBuffer();
    };
    const build = renameBuild('powerin', name);
    const anim = fs.readFileSync(file('powerin', 'anim.bytes'));
    setIcon(build, anim, 160, 160);
    for (const [i, dim] of [false, false, true, true, false].entries()) {
        const uv = 20 + build.readInt32LE(16) + i * 64 + 48;
        build.writeFloatLE(dim ? 0.5 : 0, uv);
        build.writeFloatLE(dim ? 1 : 0.5, uv + 8);
    }
    fs.mkdirSync(path.dirname(file(name, '0.png')), { recursive: true });
    fs.writeFileSync(file(name, 'build.bytes'), build);
    fs.writeFileSync(file(name, 'anim.bytes'), anim);
    await sharp({ create: { width: 688, height: 344, channels: 4, background: '#00000000' } })
        .composite([{ input: await frame(true), left: 0, top: 0 }, { input: await frame(false), left: 344, top: 0 }])
        .png().toFile(file(name, '0.png'));
}

async function main() {
    for (const name of ['radboltcollector', 'radboltreceiver', 'radboltemitter'])
        await radboltFrames(name);
    if (process.argv.includes('--radbolts')) return;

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
    for (const direction of ['in', 'out']) {
        const name = 'rail' + direction;
        const build = renameBuild('power' + direction, name);
        const anim = fs.readFileSync(file('power' + direction, 'anim.bytes'));
        setIcon(build, anim, 160, 160);
        fs.mkdirSync(path.dirname(file(name, '0.png')), { recursive: true });
        fs.writeFileSync(file(name, 'build.bytes'), build);
        fs.writeFileSync(file(name, 'anim.bytes'), anim);
        await railFrames(direction);
    }
    fs.mkdirSync(path.dirname(file('sensor', '0.png')), { recursive: true });
    await sharp({ create: { width: 688, height: 344, channels: 4, background: '#00000000' } })
        .composite([{ input: await frame(svg), left: 0, top: 0 }, { input: await frame(off), left: 344, top: 0 }])
        .png().toFile(file('sensor', '0.png'));

    const anim = fs.readFileSync(file('powerin', 'anim.bytes'));
    const sensor = renameBuild('powerin', 'sensor');
    setIcon(sensor, anim, 160, 160);
    // ui, place, off, idle, on. The right-hand sprite has a red light and a low needle.
    for (const [i, red] of [false, false, true, true, false].entries()) {
        const uv = 20 + sensor.readInt32LE(16) + i * 64 + 48;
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
