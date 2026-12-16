using System;
using UnityEngine;

namespace SlashDemo.Editor
{
    public static class BearJointValidation
    {
        public static void Verify(SlashArena arena, SlashEnemy enemy)
        {
            var gait=enemy.GetComponent<BearWalkMesh>();
            WildernessModelValidation.VerifyWalk(gait,arena.View.characterScale);
            var paw=gait.PawPosition(2);
            gait.SetSkillPose(1,-1,0,Vector2.down);
            gait.Refresh();
            if(gait.PawPosition(2).y<paw.y+.3f) throw new Exception("Bear did not raise the forepaw");
            gait.SetSkillPose(0,-1,0,Vector2.zero);
            gait.Refresh();
        }
    }
}
