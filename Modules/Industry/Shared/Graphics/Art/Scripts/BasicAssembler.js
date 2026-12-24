// Basic assembler. Each function exports a PNG data URL in a browser.
// One cell is 100 units. The housing has five extra units on each side.
const canvas = document.createElement('canvas')
const c = canvas.getContext('2d')
const ink = '#191e20', black = '#111619'
const screenTop = 129

function setup(side, units) {
  canvas.width = canvas.height = side
  c.scale(side / units, side / units)
  c.lineJoin = c.lineCap = 'round'
}

function vertical(y, bottom, ...colors) {
  const g = c.createLinearGradient(0, y, 0, bottom)
  colors.forEach((color, i) => g.addColorStop(i / (colors.length - 1), color))
  return g
}

function paint(fill, edge, width) {
  if (fill) {
    c.fillStyle = fill
    c.fill()
  }
  if (width) {
    c.strokeStyle = edge
    c.lineWidth = width
    c.stroke()
  }
}

function box(x, y, w, h, r, fill, edge, width) {
  c.beginPath()
  c.roundRect(x, y, w, h, r)
  paint(fill, edge, width)
}

function casing() {
  c.translate(5, 5)
  box(8, 18, 284, 273, 16, vertical(25, 290, '#646c71', '#333d42'), black, 6.5)
  box(8, 8, 284, 247, 16, vertical(8, 247, '#f0eee5', '#d3d7d2', '#b3bdbd'), black, 6.5)
  box(14, 14, 272, 235, 11, null, '#ffffff48', 3)
  // Recess the screen into the lid, leaving an uninterrupted lip below it.
  c.save()
  c.translate(0, screenTop)
  box(31, 2, 238, 105, 14, '#ffffff83')
  box(31, -4, 238, 106, 14, '#778586')
  box(33, 0, 234, 102, 12, '#364042', black, 4.5)
  box(39, 6, 222, 90, 7, vertical(0, 102, '#384d55', '#192b30'), ink, 2.7)
  box(48, 6, 204, 2, 1, '#506164')
  c.restore()
}

function cog(x, y) {
  c.beginPath()
  for (let tooth = 0; tooth < 8; tooth++) {
    for (const [offset, r] of [[-.5, .74], [-.26, .74], [-.18, 1], [.18, 1], [.26, .74], [.5, .74]]) {
      const angle = (tooth + offset) * Math.PI / 4
      c.lineTo(x + 55 * r * Math.cos(angle), y + 55 * r * Math.sin(angle))
    }
  }
  c.closePath()
  paint('#344247', '#283538', 2.8)
  c.beginPath()
  c.arc(x, y, 18.7, 0, Math.PI * 2)
  paint('#d2d7d1', '#25363a', 3)
}

function housing() {
  setup(620, 310)
  casing()
  return canvas.toDataURL()
}

function gear() {
  setup(256, 128)
  cog(64, 64)
  return canvas.toDataURL()
}

function icon() {
  setup(310, 310)
  casing()
  c.save()
  c.translate(150, 70)
  c.scale(104 / 128, 104 / 128)
  cog(0, 0)
  c.restore()
  // A fixed connector and progress bar for the construction menu.
  c.save()
  c.translate(79, screenTop + 50)
  c.rotate(Math.PI / 4)
  box(-13, -34, 26, 68, 4, '#99a4aa', black, 4)
  box(-34, -13, 68, 26, 4, '#c7cac0', black, 4)
  box(-15, -15, 30, 30, 6, '#c5ae7d', ink, 3)
  c.restore()
  box(123, screenTop + 43, 126, 15, 2, '#40534b')
  box(123, screenTop + 43, 73, 15, 2, '#add4c4')
  return canvas.toDataURL()
}
