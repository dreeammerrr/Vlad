using System;
using UnityEditor;
using UnityEngine;

namespace Northfall.EditorTools
{
    internal sealed class ImportArt : AssetPostprocessor
    {
        public override uint GetVersion()=>2;
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/Art/",StringComparison.Ordinal))return;
            var t=(TextureImporter)assetImporter;
            bool icon=assetPath.Contains("/Icons/");
            bool normal=assetPath.EndsWith("_N.jpg",StringComparison.Ordinal);
            bool linear=assetPath.EndsWith("_M.png",StringComparison.Ordinal);
            t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            t.wrapMode=icon?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
            t.sRGBTexture=!normal && !linear;
            t.alphaIsTransparency=!linear && !normal && assetPath.EndsWith(".png",StringComparison.Ordinal);
            t.mipmapEnabled=!icon;t.anisoLevel=icon?1:4;
            t.isReadable=false;t.maxTextureSize=icon?128:1024;
            t.textureCompression=icon?TextureImporterCompression.Uncompressed:TextureImporterCompression.Compressed;
            var platform=t.GetPlatformTextureSettings("Android");
            platform.name="Android";platform.overridden=true;platform.maxTextureSize=t.maxTextureSize;
            platform.format=icon?TextureImporterFormat.ASTC_4x4:TextureImporterFormat.ASTC_6x6;
            t.SetPlatformTextureSettings(platform);
        }
    }
}
