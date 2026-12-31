// Usage: node China/src/provinces.js dist/province-source.geojson
// Natural Earth, 1:50m, Admin 1 boundary lines (public domain).
// https://raw.githubusercontent.com/nvkelso/natural-earth-vector/v5.1.2/geojson/ne_50m_admin_1_states_provinces_lines.geojson
const fs = require('fs')
const path = require('path')
const source = JSON.parse(fs.readFileSync(process.argv[2], 'utf8'))
const lines = []
for (const { properties, geometry } of source.features) {
  if (properties.ADM0_A3 !== 'CHN') continue
  if (geometry.type === 'LineString') lines.push(geometry.coordinates)
  else if (geometry.type === 'MultiLineString') lines.push(...geometry.coordinates)
  else throw Error('Expected open boundary lines')
}
if (!lines.length) throw Error('Missing province boundaries')
// Each M starts an independent open polyline. Do not join its endpoints.
const data = lines.map(line => 'M' + line.map(([lon,lat]) =>
  lon.toFixed(3) + ',' + lat.toFixed(3)).join(' ')).join('\n')
fs.writeFileSync(path.join(__dirname, '../data/provinces.path'), data + '\n')
