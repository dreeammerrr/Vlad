"""Standalone DXC syntax and SPIR-V check against Unity 6 package headers."""
from pathlib import Path
import subprocess,os
root=Path(__file__).resolve().parents[1]
src=Path(os.environ['UNITY_DATA']).resolve()/'Resources/PackageManager/BuiltInPackages'
out=root/'Builds/ShaderCheck'
out.mkdir(parents=True,exist_ok=True)
packages=out/'Packages'
if not packages.exists():
    packages.symlink_to(src,target_is_directory=True)
count=0
for asset in (root/'Assets/Shaders').glob('*.shader'):
    code=asset.read_text().split('HLSLPROGRAM')[1].split('ENDHLSL')[0]
    source=out/(asset.stem+'.hlsl')
    source.write_text(code)
    for stage,entry,macro in [('vs','vert','VERTEX'),('ps','frag','FRAGMENT')]:
        for cascades in ([False,True] if asset.stem=='Headland' else [False]):
            for backend in ['DXIL','Vulkan']:
                target=out/(asset.stem+'_'+stage+('_cascades' if cascades else '')+'.'+backend)
                opts=['-DSHADER_TARGET=45','-DUNITY_VERSION=600000','-DUNITY_COMPILER_HLSL=1',
                      '-DUNITY_COMPILER_DXC=1','-DFOG_LINEAR=1','-DSHADER_STAGE_'+macro+'=1']
                if backend=='Vulkan':
                    opts+=['-DSHADER_API_VULKAN=1','-DSHADER_API_MOBILE=1','-spirv']
                else:opts+=['-DSHADER_API_D3D11=1']
                if cascades:opts+=['-D_MAIN_LIGHT_SHADOWS_CASCADE=1','-D_SHADOWS_SOFT=1']
                subprocess.run([os.environ.get('DXC','dxc'),*opts,'-HV','2018','-I',str(out),
                    '-T',stage+'_6_0','-E',entry,'-Fo',str(target),str(source)],check=True)
                count+=1
assert count==20
print('DXC passed. 10 DXIL and 10 Vulkan SPIR-V programs compiled.')
