using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.SakuraModCode.FourthAct.Wind;
using SakuraMod.SakuraModCode.FourthAct.Wind.Models;
using SakuraMod.TestProtocol;

namespace SakuraMod.RuntimeTests;

internal static class FlyRigScenario
{
    public static async Task<Dictionary<string, object?>> ExecuteAsync(
        SakuraTestRequest request, RuntimeAssertionCollector assertions)
    {
        var context = await CombatScenarioContext.StartAsync(request);
        var combat = await context.EnterFlyCombatAsync();
        var bird = combat.Enemies.Single(c => c.Monster is FlyMonster);
        var fly = (FlyMonster)bird.Monster!;
        var node = NCombatRoom.Instance!.GetCreatureNode(bird)!;
        var sprite = node.Visuals.GetNode<Sprite2D>("%Visuals");
        var rig = sprite.GetNode<Node2D>(FourthActRigActor.ActorNodeName);
        string Clip() => rig.Get("clip").AsString();
        assertions.True("fly_live_rig", FourthActRigActor.Find(node) is not null && sprite.SelfModulate.A == 0);
        assertions.True("fly_no_swap", !fly.AssetPaths.Contains(WindEnemyAssets.FlyGrounded)
            && !sprite.HasNode("FourthActTextureSwapController"));
        assertions.Equal("fly_initial", "Idle", Clip());
        node.SetAnimationTrigger("Hit");
        assertions.Equal("fly_recoil", "Hit", Clip());
        await CombatScenarioContext.WaitUntilAsync(() => Clip() == "Idle", "Fly recoil");

        var player = context.Player.Creature;
        player.SetMaxHpInternal(1000);
        player.SetCurrentHpInternal(1000);
        var hits = new List<string>();
        var contacts = new Dictionary<string, object?>();
        void Observe(int previous, int current)
        {
            if (current < previous)
                hits.Add($"{Clip()}:{rig.Get("cursor").AsInt32()}");
        }
        async Task Move(string id, string rest)
        {
            fly.SetMoveImmediate((MoveState)fly.MoveStateMachine!.States[id], forceTransition: true);
            await fly.PerformMove();
            await CombatScenarioContext.WaitUntilAsync(() => Clip() == rest, $"Fly {rest} after {id}");
        }

        var preferences = SaveManager.Instance.PrefsSave;
        var previousSpeed = preferences.FastMode;
        var previousCheck = NonInteractiveMode.AutoSlayerCheck;
        NonInteractiveMode.AutoSlayerCheck = static () => false;
        player.CurrentHpChanged += Observe;
        try
        {
            foreach (var speed in new[] { FastModeType.Normal, FastModeType.Fast, FastModeType.Instant })
            {
                preferences.FastMode = speed;
                hits.Clear();
                await Move("HIGH_ATTACK", "Idle");
                await Move("DIVE", "Grounded");
                contacts[speed.ToString()] = hits.ToArray();
                assertions.Equal($"fly_contacts_{speed}", "HighAttack:10,HighAttack:20,HighAttack:30,Dive:13", string.Join(",", hits));
                assertions.True($"fly_landed_{speed}", bird.GetPower<SoarPower>() is null);
                node.SetAnimationTrigger("Hit");
                assertions.Equal($"fly_ground_hit_{speed}", "GroundHit", Clip());
                await CombatScenarioContext.WaitUntilAsync(() => Clip() == "Grounded", "Fly grounded recoil");
                await Move("TAKEOFF", "Idle");
                assertions.True($"fly_airborne_{speed}", bird.GetPower<SoarPower>() is not null);
            }
            await Move("DIVE", "Grounded");
            assertions.Equal("fly_death_duration", fly.DeathAnimLengthOverride, node.StartDeathAnim(false));
            var animation = rig.Get("player").As<AnimationPlayer>();
            assertions.Equal("fly_ground_death", "GroundDeath", animation.CurrentAnimation.ToString());
            await CombatScenarioContext.WaitUntilAsync(() => !rig.Visible, "Fly feather dispersal");
        }
        finally
        {
            player.CurrentHpChanged -= Observe;
            preferences.FastMode = previousSpeed;
            NonInteractiveMode.AutoSlayerCheck = previousCheck;
        }
        return contacts;
    }
}
