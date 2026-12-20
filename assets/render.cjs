const fs = require('node:fs');
const path = require('node:path');
const sharp = require('sharp');

const root = path.join(__dirname, '../src/Mods');
const sky = fs.readFileSync(path.join(__dirname, 'sky.svg'), 'utf8');
const render = svg => sharp(Buffer.from(svg), { density: 288 }).png().toBuffer();

async function draw(name) {
    const mod = path.join(root, name);
    const svg = fs.readFileSync(path.join(__dirname, name + '.svg'), 'utf8');
    const accent = svg.match(/data-accent="(#[0-9a-f]{6})"/i)?.[1];
    if (!accent) throw Error('Missing data-accent on ' + name);
    const art = await render(svg);
    await sharp(art).resize(128).toFile(path.join(mod, 'icon.png'));

    // Keep the cut-paper shadow off the transparent icon.
    const shadow = await sharp(art).linear([0, 0, 0, 0.65], [32, 23, 51, 0])
        .extract({ left: 0, top: 0, width: 1024, height: 1000 }).png().toBuffer();
    const background = await render(sky.replaceAll('#00ffff', accent));
    const cover = await sharp(background).composite([
        { input: shadow, top: 24, left: 0 }, { input: art }
    ]).png().toBuffer();
    await sharp(cover).resize(512).removeAlpha().toFile(path.join(mod, 'preview.png'));
    console.log(name);
}

async function main() {
    const mods = fs.readdirSync(root).filter(name => fs.existsSync(path.join(root, name, 'mod.yaml')));
    const names = process.argv.slice(2);
    if (!names.length || names.includes('ui-icons')) {
        const icons = path.join(__dirname, 'ui-icons.svg');
        const alpha = await sharp(icons, { density: 288 }).resize(120, 40).flip().extractChannel('alpha').raw().toBuffer();
        fs.writeFileSync(path.join(root, '../Ovoni.UI/icons.alpha'), alpha);
    }
    for (const name of names.length ? names : mods) {
        if (name === 'ui-icons') continue;
        if (!mods.includes(name)) throw Error('Unknown mod ' + name);
        await draw(name);
    }
}

main().catch(error => {
    console.error(error);
    process.exitCode = 1;
});
