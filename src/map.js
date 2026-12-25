// Decode TopoJSON once. Keep exterior rings and holes for even-odd filling.
const fs = require('fs'), atlas = require('../data/world.json')
const { scale, translate } = atlas.transform
const arcs = atlas.arcs.map(arc => {
  let x = 0, y = 0
  return arc.map(([dx,dy]) => [(x+=dx)*scale[0]+translate[0],(y+=dy)*scale[1]+translate[1]])
})
const buffers = []
for (const country of atlas.objects.countries.geometries) {
  const rings = country.type==='Polygon' ? country.arcs : country.arcs.flat()
  for(const ring of rings){
    const pts = ring.flatMap(i=>i<0?arcs[~i].slice().reverse():arcs[i])
    const buf = Buffer.alloc(4+8*pts.length)
    buf.writeInt32LE(pts.length)
    pts.forEach(([x,y],i)=>{buf.writeFloatLE(x,i*8+4);buf.writeFloatLE(y,i*8+8)})
    buffers.push(buf)
  }
}
fs.writeFileSync('data/map.bin',Buffer.concat(buffers))
