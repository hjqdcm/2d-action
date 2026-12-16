using System;
using System.IO;
using UnityEditor.AssetImporters;

namespace SlashDemo.Editor
{
    // Ship native skinned meshes in Resources. Keep the procedural design as the source
    // of truth and let Unity reimport on geometry or rig changes.
    [ScriptedImporter(1, "wildmesh")]
    public sealed class WildernessMeshImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            var kind = (WildernessCreature)Enum.Parse(typeof(WildernessCreature),
                File.ReadAllText(context.assetPath).Trim());
            const string scripts = "Assets/SlashDemo/Scripts/";
            context.DependsOnSourceAsset(scripts + "WildernessGeometry.cs");
            context.DependsOnSourceAsset(scripts + "WildernessModel.cs");
            context.DependsOnSourceAsset(scripts + (kind switch
            {
                WildernessCreature.Bear => "RockBearGeometry.cs",
                WildernessCreature.Ape => "MountainApeGeometry.cs",
                _ => "JadeSnakeGeometry.cs"
            }));
            var combat = WildernessModel.BakeSkin(kind, true);
            var closeUp = WildernessModel.BakeSkin(kind, false);
            context.AddObjectToAsset("Combat", combat);
            context.AddObjectToAsset("CloseUp", closeUp);
            context.SetMainObject(combat);
        }
    }
}
