"""Memory Station, Room 380: the television on the office wall (set 'tv'). The picture itself is a plain square that Unity lays on the glass.
Front towards -y. Tele_Body: origin in the middle of the glass. Tele_Mount: origin on the wall, at the height of the arm."""
from station_new import *
GW, GH = .930, .523      # the picture, 16 : 9 (42 inches)
def body():
    m = Mod('Tele_Body'); w, t, b = GW / 2 + .026, GH / 2 + .026, -GH / 2 - .062; B = 'black'; m.dens = 1.2
    m.box(-w, w, .012, .062, b, t, B, .010, ''); g, h = GW / 2, GH / 2                                   # the shell
    for x0, x1, z0, z1 in ((-w, w, h, t), (-w, w, b, -h), (-w, -g, -h - .004, h + .004), (g, w, -h - .004, h + .004)): m.box(x0, x1, -.010, .030, z0, z1, B, .005)      # the frame stands before the glass
    m.quad((-g, .0035, -h), (g, .0035, -h), (g, .0035, h), (-g, .0035, h), 'void')
    m.box(-w + .004, w - .004, -.0115, -.008, b + .004, b + .010, 'steelw', .001)                        # a strip of bright metal below
    m.box(-.330, .330, .058, .112, -.205, .165, B, .022); m.dens = 1.; m.part(keep=False)                # the hump behind, with its vents
    for i in range(26): x = -.30 + i * .024; m.box(x - .005, x + .005, .070, .100, .1645, .1656, 'void', 0); m.box(x - .005, x + .005, .1115, .1126, .05, .13, 'void', 0)
    for i in range(44): x = -.215 + i * .010; m.box(x - .0028, x + .0028, -.0104, -.0098, b + .020, b + .040, 'void', 0)      # the loudspeaker
    m.box(g - .075, g - .035, -.0106, -.0098, b + .022, b + .038, 'dark', .001); m.lathe([(.0036, 0), (.0036, .0012), (.0022, .0020), (0, .0020)], (g - .012, -.0098, b + .030), (0, -1, 0), 'dark', 14)      # receiver, standby light
    for i in range(5): m.box(w - .0004, w + .0022, .012, .026, -.06 + i * .030, -.042 + i * .030, 'dark', .0008)      # keys on the side
    for x in (-.1, .1):
        for z in (-.1, .1): m.bolt((x, .118, z), (0, 1, 0), .010, .006, 'steel')
    m.part(keep=True); return m
def mount():
    """plate, short arm, head plate; the cables go to a socket below"""
    m = Mod('Tele_Mount'); G = 'dark'; m.box(-.115, .115, -.006, 0, -.13, .13, G, .003, '+y'); m.box(-.030, .030, -.062, -.006, -.055, .055, G, .004)
    m.cyl((0, -.045, -.066), (0, -.045, .066), .017, 'steelw', 18, .002); m.box(-.020, .020, -.108, -.045, -.030, .030, G, .004); m.box(-.125, .125, -.114, -.108, -.125, .125, G, .003); m.part(keep=False)
    for x in (-.085, .085):
        for z in (-.10, .10): m.bolt((x, -.006, z), (0, -1, 0), .011, .008, 'steel')
    m.part(keep=True); z = -.505
    for x in (.150, .235): m.box(x - .038, x + .038, -.046, 0, z - .040, z + .040, 'grey', .006, '+y'); m.lathe([(.024, 0), (.024, .003), (.020, .003), (.019, -.010), (0, -.010)], (x, -.046, z), (0, -1, 0), 'grey', 24)
    m.cyl((.150, -.040, z), (.150, -.074, z), .0185, 'black', 20, .004); m.cyl((.235, -.040, z), (.235, -.062, z), .007, 'steelw', 14, .001)
    m.tube(smooth([(.150, -.070, z), (.150, -.092, z - .012), (.146, -.085, z - .055), (.120, -.055, z - .070), (.095, -.032, z - .020), (.085, -.026, z + .10), (.070, -.045, z + .24), (.062, -.085, z + .34)], 7), .0042, 'black', 8)
    m.tube(smooth([(.235, -.058, z), (.236, -.084, z + .004), (.225, -.070, z + .070), (.190, -.030, z + .115), (.135, -.028, z + .19), (.110, -.050, z + .27), (.105, -.085, z + .35)], 7), .0034, 'steelw' if False else 'grey', 8)
    m.tube([(.235, -.016, z - .040), (.235, -.016, z - .30)], .010, 'grey', 10); m.tube([(.150, -.016, z - .040), (.150, -.016, z - .30)], .010, 'grey', 10); return m
def tv(): return [body(), mount()]
AT = dict(Tele_Body=Matrix.Translation((0, -.245, 1.40)) @ Matrix.Rotation(-.12, 4, 'X'), Tele_Mount=Matrix.Translation((0, 0, 1.40)))
def at_tv(n): return [AT[n]]
views_tv = [((.75, -1.9, 1.35), (0, -.1, 1.30), 45), ((1.05, -.85, 1.02), (.05, -.06, 1.25), 50)]
lamps_tv = [(-1., -2.2, 3.2), (1.6, -2.0, 3.1)]
