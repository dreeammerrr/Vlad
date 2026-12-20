"""Offline asset integrity checks. Python 3.9+ standard library only."""
import io, math, re, struct, json, pathlib
root=pathlib.Path(__file__).resolve().parents[1]
assets=root/'Assets'
def catalog(folder, extension):
    return {f.stem for f in (assets/folder).glob('*.'+extension)}
def check_mesh(f):
    b=io.BytesIO(f.read_bytes())
    def read(fmt):
        fmt='<'+fmt
        return struct.unpack(fmt,b.read(struct.calcsize(fmt)))
    groups,=read('i')
    assert 0<groups<=16,f
    verts=triangles=0
    for _ in range(groups):
        material=b.read(read('B')[0]).decode()
        assert material in materials,(f,material)
        v,n=read('ii')
        assert v>=3 and n%3==0
        data=read(str(v*8)+'f')
        assert all(map(math.isfinite,data))
        idx=read(str(n)+'i')
        assert 0<=min(idx)<=max(idx)<v
        verts+=v
        triangles+=n//3
    frames,=read('i')
    assert frames==(56 if f.stem=='Fox' else 0)
    poses=set()
    for _ in range(frames):
        p=read(str(verts*6)+'f')
        assert all(map(math.isfinite,p))
        poses.add(p[::36])
    assert len(poses)>=frames*.8
    for _ in range(read('i')[0]):
        c=read('6f')
        assert min(c[3:])>0
    assert b.read()==b'',f
    return triangles
materials=catalog('Materials','mat')
meshes={p.stem:check_mesh(p) for p in (assets/'Art/Models').glob('*.bytes')}
assert len(meshes)==28
for k in 'Boulder Case Drum Fern Fir Grass Log'.split():
    assert meshes[k]>meshes[k+'Far']>0
print(len(meshes),'meshes,',sum(meshes.values()),'triangles, all submeshes, LODs, animation poses and colliders valid')
ids={}
for p in assets.rglob('*.meta'):
    g=re.search(r'^guid: ([a-f0-9]{32})',p.read_text(),re.M)[1]
    assert g not in ids,(p,ids.get(g))
    ids[g]=p
    assert p.with_suffix('').exists(),p
urp={'933532a4fcc9baf4fa0491de14d08ed7','650dd9526735d5b46b79224bc6e94025',
     'de640fe3d0db1804a85f9fc8f5cadab6','bf2edee5c58d82540a51f03df9d42094'}
for p in [*(assets/'Rendering').glob('*.asset'),*(assets/'Materials').glob('*.mat'),assets/'Northfall.prefab',assets/'Scenes/Island.unity',root/'ProjectSettings/EditorBuildSettings.asset']:
    for g in re.findall(r'guid: ([0-9a-f]{32})',p.read_text()):
        assert g in ids or g in urp,(p,g)
for q in range(4):
    for s in range(5):
        path=assets/f'Rendering/Mobile{q}_{s}.asset'
        assert 'm_RenderScale: %.1f'%(0.6+s*.1) in path.read_text()
icons=catalog('Art/Icons','png')
for p in (assets/'Art').rglob('*.png'):
    raw=p.read_bytes()
    assert raw.startswith(b'\x89PNG\r\n\x1a\n') and raw.endswith(b'IEND\xaeB`\x82')
    x,y=struct.unpack('>II',raw[16:24])
    assert (x,y)==((128,128) if p.parent.name=='Icons' else (1024,1022) if p.stem=='Cloth_M' else (1024,1024)),p
for p in (assets/'Art').rglob('*.jpg'):
    raw=p.read_bytes()
    assert raw[:2]==b'\xff\xd8' and raw[-2:]==b'\xff\xd9'
src='\n'.join(p.read_text() for p in (assets/'Scripts').glob('*.cs'))
symbols=set(re.findall(r'(?:ui\.Icon|Meter)\((?:\d+,)?"([a-z0-9-]+)"',src))
for names in re.findall(r'(?:ControlIcons|ItemIcons|PartIcons)=\{(.*?)\}',src):
    symbols.update(re.findall('"([a-z0-9-]+)"',names))
assert not symbols-icons,symbols-icons
sounds=catalog('Audio','ogg')
for p in (assets/'Audio').glob('*.ogg'):
    data=p.read_bytes()
    assert data.startswith(b'OggS') and b'vorbis' in data
assert {'item_wood_01','wood_01','metal_02','stones_02','creature_hurt_02','shoot_01','explosion_02','wind','0','1','2'}==sounds
assert len(list((assets/'Art/Textures').glob('*.jpg')))+len(list((assets/'Art/Textures').glob('*.png')))==58
assert len(materials)==25
assert json.loads((root/'Packages/manifest.json').read_text())['dependencies']['com.unity.render-pipelines.universal']=='17.0.3'
print('Asset references valid.',len(materials),'materials, 20 render profiles, 58 textures,',len(icons),'icons,',len(sounds),'audio clips.')
for path in assets.rglob('*'):
    if path.suffix!='.meta':
        assert pathlib.Path(str(path)+'.meta').exists(),path
for name in ['Interface','Controls']:
    symbols=set(re.findall(r'"([a-z][a-z0-9-]*)"',(assets/('Scripts/'+name+'.cs')).read_text()))
    assert not symbols-icons, symbols-icons
print('All asset metadata and UI lookup keys present.')
