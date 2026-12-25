"""Memory Station: everything that is worked by hand, on one 4K set: the stand of the two machines, the transfer switch, the desk of Room 380."""
import station_power as P, station_gen as D
from station_new import *
def panel(): return [P.stand(), P.lever_start(), P.lever_reg(), P.lever_couple(), P.marker(), needle('Stand_Needle', .108), P.pointer(), P.transfer(), P.handle(), P.blades(), needle('Transfer_Needle', .088), P.pilot(), D.desk(), D.key(), D.lever()]
STILL = ('Stand', 'Transfer_Box', 'Desk')
def at_panel(name):
    T = Matrix.Translation
    if not name.startswith('Desk'): return P.at_twin(name)
    d = T((-3.4, -1.53, 0)); s = math.atan2(.065, D.PY); L = d @ T((0, 0, .935)) @ Matrix.Rotation(s, 4, 'X')
    return dict(Desk=[d], Desk_Start=[L @ T((-.44, .16, .021)) @ RZ(.9)], Desk_Feeder=[L @ T((.48, .155, -.03)) @ RX(.45)])[name]
views_panel = [((-.55, -3.05, 1.62), (.02, -.6, 1.25), 62), ((2.6, -2.3, 1.6), (3.2, -.5, 1.3), 58), ((-3.2, -2.75, 1.62), (-3.4, -1.3, 1.12), 62), ((.45, -2.2, 1.6), (.5, -1.2, 1.22), 40)]
lamps_panel = [(-1., -2.8, 3.2), (3., -2.6, 3.1), (-3.4, -3.2, 3.3)]
