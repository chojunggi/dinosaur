"""Build the R3 fossil shell in world metres, negative Z facing the plaza."""
import numpy as np
from skimage.measure import marching_cubes
from pathlib import Path
from scipy.ndimage import gaussian_filter
import sys
out=Path(sys.argv[1] if len(sys.argv)>1 else 'Temp/CaveTest')
step=.048
origin=(-5.28,2.4,-26.2)
x,y,z=[v.astype('f') for v in np.ogrid[-5.28:5.29:step,2.4:8.9:step,-26.2:-19.8:step]]
a=np.abs(x)
def bump(p):return np.exp(-p*p)
def sm(a,b,r):
    return np.minimum(a,b)-.25*r*np.maximum(1-np.abs(a-b)/r,0)**2
def cap(a,b,r):return -sm(-a,-b,r)
# Cranial table, raised supraorbital rims and paired maxillae
upper=7.37+.40*bump(a/.56)+.52*bump((a-2.38)/.61)-.075*a
lower=5.24-1.12*(1-bump(a/2.2))-.31*bump((a-3.06)/.38)+.19*bump((a-3.73)/.48)
outer=4.62-.61*(y-4.04)-.11*bump((y-5.7)/.8)
outline=cap(cap(y-upper,lower-y,.59),(a-outer)*.85,.56)
depth=-24.47+.101*a*a+.28*(y-5.1)-.26*bump(a/.85)-.20*bump((y-lower)/.37)
d=z-depth
def hole(X,Y,W,H,slope=0):
    u=(a-X-slope*(y-Y))/W
    return (np.sqrt(u*u+((y-Y)/H)**2)-1)*min(W,H)
h=hole(.45,6.3,.225,.39,-.15)
for args in [(2.23,6.41,.438,.617,-.07),(1.49,6.03,.165,.61,-.61),(3.19,5.92,.265,.714,-.73),(2.91,4.92,.31,.285,-.63)]:
    h=sm(h,hole(*args),.07)
edge=np.minimum(-outline,h)
thickness=.49+.28*bump(a/1.36)+.16*bump((y-lower)/.34)+.19*bump((y-upper+.21)/.3)
surface=cap(np.abs(d)-thickness,outline,.41)
surface=cap(surface,-h-.055*d,.235)
# Zygomatic bars taper into the existing ascending jaw.
bar=(np.sqrt(((a-(3.89+.20*(y-3.5)))/.39)**2+((z+23.12-.19*(y-3.5))/.52)**2)-1)*.42
surface=sm(surface,cap(bar,np.abs(y-3.87)-.85,.3),.37)
surface+=.021*np.sin(7*x+4*y)*np.cos(9*y-1.7*z)+.013*np.cos(15*x+9*z)*np.sin(14*y)
surface+=.032*bump((x+.021*np.sin(19*y))/.044)
def export(field,org,pitch,name):
    pts,tri,_,_=marching_cubes(gaussian_filter(field,.72),0,spacing=(pitch,)*3,allow_degenerate=False,gradient_direction='ascent')
    pts+=np.array(org)
    p,q,r=pts[tri].transpose(1,0,2)
    if (p*np.cross(q,r)).sum()<0:tri=tri[:,::-1]
    with open(out/(name+'.bin'),'wb') as f:
        np.array([len(pts),tri.size],'<i4').tofile(f)
        pts.astype('<f4').tofile(f);tri.astype('<i4').tofile(f)
    print(name,len(pts),tri.shape)
export(surface,origin,step,'cranium')
