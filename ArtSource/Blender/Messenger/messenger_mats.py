"""Materials for things the size of a hand: fine scratches, worn edges, grease on the keys. Metres."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'PostArtifact'))
from station_mats import G


def worn(name, col, rough=.46, metal=0., edge=.0018, bare=(.36, .35, .33), wear=1., grain=.35, scratch=1., dust=.35, grease=0.):
    g = G(name); M = g.math; big = g.noise(g.pos, 26, 5); c = g.mix(g.ramp(big, .3, .7), [x * .80 for x in col] + [1], [x * 1.12 for x in col] + [1])
    rub = g.ramp(g.noise(g.pos, 75, 7, .68), .43, .58); e = M('MULTIPLY', M('MULTIPLY', g.ramp(g.edge(edge), .006, .055), rub), wear, clamp=True)      # bare edges where hands and tables rub
    chips = M('MULTIPLY', g.ramp(g.noise(g.pos, 210, 8, .72), .715, .728), wear * .9, clamp=True); b = M('MAXIMUM', e, chips)
    s = 0.
    for i, (r, f, lo) in enumerate((((.4, .9, 1.1), (3, 520, 520), .735), ((1.3, .5, .2), (520, 4, 520), .745), ((.2, 1.6, .7), (520, 520, 3), .75))): q = g.ramp(g.noise(g.scale(g.pos, f, r), 1., 2, .5), lo - .045, lo - .005); s = M('MAXIMUM', s, q) if i else q
    s = M('MULTIPLY', s, g.ramp(g.noise(g.pos, 33, 3), .40, .62)); s = M('MULTIPLY', s, scratch * .8, clamp=True); c = g.mix(s, c, [min(1, x * 2.4 + .06) for x in col] + [1]); c = g.mix(b, c, g.mix(g.noise(g.pos, 300, 4), [x * .55 for x in bare] + [1], [*bare, 1]))
    ao = g.n.new('ShaderNodeAmbientOcclusion'); ao.samples = 8; ao.inputs['Distance'].default_value = .0028; gap = M('MULTIPLY', g.ramp(ao.outputs[1], .80, .35), g.ramp(g.noise(g.pos, 120, 5), .25, .60)); c = g.mix(M('MULTIPLY', gap, dust), c, (.115, .100, .078, 1))      # dust in the corners
    r = M('ADD', rough, M('MULTIPLY', M('SUBTRACT', g.noise(g.pos, 55, 6, .62), .5), .30)); r = M('ADD', r, M('MULTIPLY', gap, .22)); r = M('SUBTRACT', r, M('MULTIPLY', M('MULTIPLY', b, .22), 1.)); r = M('ADD', r, M('MULTIPLY', s, .12))
    if grease: r = M('SUBTRACT', r, M('MULTIPLY', g.ramp(g.noise(g.pos, 95, 5), .42, .60), grease))
    h = M('SUBTRACT', M('MULTIPLY', g.noise(g.pos, 1900, 2), grain), M('ADD', M('MULTIPLY', b, .9), M('MULTIPLY', s, .5))); return g.end(c, M('MAXIMUM', r, .12), M('MAXIMUM', M('MULTIPLY', b, .85), metal), g.bump(h, .00010, .8))


def ink(name, col, back, gone=.50):
    """printed letters, partly worn off"""
    g = G(name); k = g.ramp(g.noise(g.pos, 420, 7, .7), gone + .05, gone + .13); k = g.math('MULTIPLY', k, g.ramp(g.noise(g.pos, 60, 3), .30, .62)); return g.end(g.mix(k, (*col, 1), (*back, 1)), .55)


def plain(name, col, rough): g = G(name); return g.end((*col, 1), rough)


MATS = dict(case=lambda n: worn(n, (.052, .057, .055), .50, 0., .0022, wear=1.), back=lambda n: worn(n, (.030, .032, .032), .55, 0., .0018, wear=.7), bezel=lambda n: worn(n, (.012, .013, .013), .42, 0., .0006, wear=.25, dust=.6), rub=lambda n: worn(n, (.021, .021, .021), .74, 0., .0008, (.06, .058, .055), .5, .9, .7, .55),
    key=lambda n: worn(n, (.030, .031, .032), .48, 0., .0004, (.075, .073, .070), .7, .5, .5, .8, .16), keyd=lambda n: worn(n, (.060, .062, .060), .50, 0., .0004, (.11, .108, .10), .7, .5, .5, .8, .16), keya=lambda n: worn(n, (.040, .052, .044), .46, 0., .0004, (.10, .11, .10), .7, .5, .5, .8, .18),
    metalc=lambda n: worn(n, (.30, .295, .28), .36, 1., .0004, (.55, .54, .52), .6, .2, 1., .8), ink=lambda n: ink(n, (.42, .43, .40), (.045, .047, .046)), inkd=lambda n: ink(n, (.030, .030, .030), (.27, .265, .245), .60), inkg=lambda n: ink(n, (.16, .52, .22), (.040, .052, .044), .58), plate=lambda n: worn(n, (.27, .265, .245), .5, 0., .0004, (.14, .13, .12), .8, .3, 1., .7), void=lambda n: plain(n, (.004, .004, .004), .9), lens=lambda n: plain(n, (.10, .012, .010), .16))
