// Draws the installer's pictures from the logo, in the sizes Inno Setup uses at 100%, 150% and 200% scaling:
//   node tools/render-installer-images.js   (needs Playwright)
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');

const root = path.join(__dirname, '..');
const out = path.join(root, 'installer', 'images');
const logo = fs.readFileSync(path.join(root, 'docs/brand/logo.svg'), 'utf8');
const font = fs.readFileSync(path.join(root, 'src/DbdSettings.App/Assets/Fonts/Oswald-600.ttf')).toString('base64');
const style = `@font-face{font-family:Oswald;src:url(data:font/ttf;base64,${font})}
  *{margin:0;box-sizing:border-box} body{width:100vw;height:100vh;overflow:hidden;font-family:Oswald;color:#efe6d5}`;

const welcome = `<style>${style}
  body{background:
    radial-gradient(90vw 34vh at 50% 30%, #7a1018aa, transparent),
    radial-gradient(130vw 30vh at 20% 104%, #58607055, transparent),
    linear-gradient(#0f0a0c, #0b0a0c);border-right:.6vw solid #8e1019}
  svg{position:absolute;left:14vw;top:15vh;width:72vw;height:auto;filter:drop-shadow(0 0 7vw #e5202b88)}
  .name{position:absolute;left:0;right:0;top:59vh;text-align:center;font-size:14.6vw;line-height:1.2}
  .line{position:absolute;left:36vw;right:36vw;top:81.5vh;height:.9vw;background:#e5202b}
</style>${logo}<div class="name">DbD Settings<br>Changer</div><div class="line"></div>`;

const back = `<style>${style}
  body{background:
    radial-gradient(75vw 80vh at 92% -5%, #5a0d14, transparent),
    radial-gradient(70vw 45vh at 25% 112%, #2a2e36, transparent), #0b0a0c}
</style>`;

const small = `<style>${style} svg{display:block;width:100vw;height:100vh}</style>${logo}`;

const pictures = [
  ['welcome', welcome, [[202, 386], [336, 643], [430, 824]]],
  ['back', back, [[596, 432], [994, 720], [1272, 922]]],
  ['small', small, [[58, 58], [97, 97], [124, 124]]],
];

/** Encodes raw RGBA pixels as a BMP: 32-bit when transparent, 24-bit otherwise. */
function bmp(width, height, rgba, alpha) {
  const bytes = alpha ? 4 : 3;
  const stride = Math.ceil((width * bytes) / 4) * 4;
  const file = Buffer.alloc(54 + stride * height);
  file.write('BM');
  file.writeUInt32LE(file.length, 2);
  file.writeUInt32LE(54, 10);
  file.writeUInt32LE(40, 14);
  file.writeInt32LE(width, 18);
  file.writeInt32LE(height, 22);
  file.writeUInt16LE(1, 26);
  file.writeUInt16LE(bytes * 8, 28);
  file.writeUInt32LE(stride * height, 34);
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      const from = (y * width + x) * 4;
      const to = 54 + (height - 1 - y) * stride + x * bytes;
      file[to] = rgba[from + 2];
      file[to + 1] = rgba[from + 1];
      file[to + 2] = rgba[from];
      if (alpha) file[to + 3] = rgba[from + 3];
    }
  }
  return file;
}

(async () => {
  fs.mkdirSync(out, { recursive: true });
  const browser = await chromium.launch();
  for (const [name, html, sizes] of pictures) {
    for (const [width, height] of sizes) {
      const page = await browser.newPage({ viewport: { width, height } });
      await page.setContent(html);
      await page.evaluate(() => document.fonts.ready);
      const png = (await page.screenshot({ omitBackground: true })).toString('base64');
      const pixels = await page.evaluate(async ([data, w, h]) => {
        const image = new Image();
        image.src = 'data:image/png;base64,' + data;
        await image.decode();
        const context = new OffscreenCanvas(w, h).getContext('2d');
        context.drawImage(image, 0, 0);
        return Array.from(context.getImageData(0, 0, w, h).data);
      }, [png, width, height]);
      fs.writeFileSync(path.join(out, `${name}-${width}x${height}.bmp`), bmp(width, height, pixels, name === 'small'));
      await page.close();
    }
  }
  await browser.close();
})();
