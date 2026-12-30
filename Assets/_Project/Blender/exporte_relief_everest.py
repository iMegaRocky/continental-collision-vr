# Exporte le relief réel du massif de l'Everest pour Unity, avec la bibliothèque de BlenderGIS.
#
# Lancement (sans interface) :
#   Blender -b --factory-startup -P Assets/_Project/Blender/exporte_relief_everest.py -- <dem.tif> <dossier_sortie>
#
# Entrée  : GeoTIFF d'altitudes en WGS84 (ex. service GMRT utilisé par BlenderGIS, sans clé :
#           https://www.gmrt.org/services/GridServer?west=86.64&east=87.12&south=27.82&north=28.14&layer=topo&format=geotiff&resolution=max)
# Sorties : Relief_Everest.bytes  (grille d'altitudes locale, mètres, origine = Kala Patthar)
#           Relief_Everest_Sommets.txt (nom;x;z;altitude des sommets, repère Unity)
#
# Repère Unity : +z = est (regard depuis le belvédère vers l'Everest), +x = sud, y = altitude.
# Format .bytes (petit-boutiste) : int32 nx, int32 nz, float32 cellule, float32 x0, float32 z0,
#   float32 altitudeOrigine, puis nx*nz int16 (altitude en m), rangée par rangée (z croissant).
import sys, struct, math
import numpy as np

sys.path.insert(0, "/Users/ahmedyassine/VR_Base_Template/Outils/BlenderGIS")
from core.georaster import GeoRaster  # lecture GeoTIFF de BlenderGIS

args = sys.argv[sys.argv.index("--") + 1:]
tif, sortie = args[0], args[1]

ORIGINE = (86.8286, 27.9957)      # Kala Patthar (lon, lat)
CELLULE = 50.0                    # pas de la grille exportée (m)
X_MIN, X_MAX = -15500.0, 19000.0  # sud (+) / nord (−)
Z_MIN, Z_MAX = -8000.0, 28000.0   # ouest (−) / est (+)
SOMMETS = [("Everest", 86.9250, 27.9881, 8849), ("Lhotse", 86.9333, 27.9617, 8516),
           ("Nuptse", 86.8864, 27.9672, 7861), ("Pumori", 86.8283, 28.0153, 7161),
           ("Ama Dablam", 86.8614, 27.8617, 6812), ("Makalu", 87.0889, 27.8897, 8485),
           ("Cho Oyu", 86.6608, 28.0942, 8188), ("Kala Patthar", 86.8286, 27.9957, 5644)]

r = GeoRaster(tif)
a = r.readAsNpArray().data.astype(np.float64)
g = r.georef

# Bouche les rares trous (NaN) par la moyenne des voisins, passe après passe.
for _ in range(50):
    trous = np.isnan(a)
    if not trous.any():
        break
    p = np.pad(a, 1, constant_values=np.nan)
    voisins = np.stack([p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:]])
    moy = np.nanmean(voisins, axis=0)
    a[trous] = moy[trous]
a = np.nan_to_num(a, nan=float(np.nanmin(a)))

M_LAT = 110574.0
M_LON = 111320.0 * math.cos(math.radians(ORIGINE[1]))

def pixel(lon, lat):
    x, y = g.geoToPx(lon, lat)
    return x, y

def altitude(lon, lat):
    """Altitude bilinéaire au point (lon, lat)."""
    x, y = pixel(lon, lat)
    x = min(max(x, 0.0), a.shape[1] - 1.001); y = min(max(y, 0.0), a.shape[0] - 1.001)
    i, j = int(y), int(x); fy, fx = y - i, x - j
    return ((a[i, j] * (1 - fx) + a[i, j + 1] * fx) * (1 - fy)
            + (a[i + 1, j] * (1 - fx) + a[i + 1, j + 1] * fx) * fy)

def lonlat(x, z):
    """Repère Unity (x sud, z est) → (lon, lat)."""
    return ORIGINE[0] + z / M_LON, ORIGINE[1] - x / M_LAT

def unity(lon, lat):
    return -(lat - ORIGINE[1]) * M_LAT, (lon - ORIGINE[0]) * M_LON

nx = int((X_MAX - X_MIN) / CELLULE) + 1
nz = int((Z_MAX - Z_MIN) / CELLULE) + 1
grille = np.empty((nz, nx), dtype=np.int16)
for iz in range(nz):
    z = Z_MIN + iz * CELLULE
    for ix in range(nx):
        lon, lat = lonlat(X_MIN + ix * CELLULE, z)
        grille[iz, ix] = int(round(altitude(lon, lat)))

alt0 = float(altitude(*ORIGINE))
with open(sortie + "/Relief_Everest.bytes", "wb") as f:
    f.write(struct.pack("<iiffff", nx, nz, CELLULE, X_MIN, Z_MIN, alt0))
    f.write(grille.astype("<i2").tobytes())

with open(sortie + "/Relief_Everest_Sommets.txt", "w", encoding="utf-8") as f:
    for nom, lon, lat, officielle in SOMMETS:
        x, z = unity(lon, lat)
        # Sommet du modèle numérique : point le plus haut dans un rayon de 300 m.
        best = (x, z, altitude(lon, lat))
        for dx in range(-300, 301, 25):
            for dz in range(-300, 301, 25):
                h = altitude(*lonlat(x + dx, z + dz))
                if h > best[2]:
                    best = (x + dx, z + dz, h)
        f.write(f"{nom};{best[0]:.0f};{best[1]:.0f};{officielle}\n")

print(f"[Relief] grille {nx}x{nz} à {CELLULE} m, altitude origine {alt0:.0f} m, max {grille.max()} m")
