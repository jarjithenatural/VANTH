"""The Plant: bakes one of its sets to a 4K set. Same baker as the laboratories (fac_hero.py, unchanged), other sets, other folder, a few more paints.
   blender -b --factory-startup --python plant_hero.py -- <root> <drive|ctrl|doors> <pixels> [preview.jpg] [look] | export"""
import sys,os; HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE); s=open(HERE+'/fac_hero.py',encoding='utf-8').read()
MORE='''
def iron(name, tone, rough, rust=.5):
    """machined or cast iron in a plant: oiled, darker where hands never go, a little brown in the corners"""
    g = T.G(name); n = g.noise(g.pos, 7, 8, .66); f = g.noise(g.pos, 160, 3); c = g.mix(g.ramp(n, .3, .7), [tone * .72] * 2 + [tone * .70, 1], [tone * 1.12] * 2 + [tone * 1.08, 1]); br = g.math('MULTIPLY', g.ramp(g.noise(g.pos, 3.1, 8, .7), .56, .74), rust); c = g.mix(br, c, (.115, .062, .034, 1)); e = g.ramp(g.edge(.004), .03, .16); c = g.mix(g.math('MULTIPLY', e, .55), c, (.56, .55, .53, 1))
    r = g.math('ADD', rough, g.math('MULTIPLY', n, .14)); r = g.math('ADD', r, g.math('MULTIPLY', br, .28)); r = g.math('SUBTRACT', r, g.math('MULTIPLY', e, .10), 0, True); return g.end(c, r, g.math('SUBTRACT', 1., g.math('MULTIPLY', br, .85)), g.bump(f, .0004, .5))
ALL.update(mach=lambda: coat('mach', (.085, .125, .118), .36, .75, .55), fan=lambda: iron('fan', .30, .42, .55), cast=lambda: iron('cast', .27, .34, .35), steelw=lambda: iron('steelw', .42, .30, .22), yellow=lambda: coat('yellow', (.56, .335, .028), .38, .85, .5), wheelr=lambda: coat('wheelr', (.30, .028, .020), .32, .8, .6), copper=lambda: plain('copper', (.50, .25, .14), .30, 1., .3), plate=lambda: stainless('plate', .50, .30), grip=lambda: plain('grip', (.022, .022, .022), .36), gripr=lambda: plain('gripr', (.32, .026, .018), .32), shut=lambda: coat('shut', (.20, .225, .22), .40, .7, .6), doorp=lambda: coat('doorp', (.105, .150, .145), .38, .7, .7), liftp=lambda: stainless('liftp', .46, .30, 'z'))
import plant_sets as src
'''
for a,b in (("from fkit import *;","from pkit import *;"),("Fac_Labels.png","Pla_Labels.png"),("import fac_sets as src\n",MORE),("'Fac_' + WHAT","'Pla_' + WHAT")): assert a in s,a; s=s.replace(a,b)
exec(compile(s,HERE+'/fac_hero.py','exec'))
