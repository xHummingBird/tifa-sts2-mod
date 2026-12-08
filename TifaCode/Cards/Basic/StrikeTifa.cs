using BaseLib.Extensions;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Tifa.TifaCode.Extensions;

namespace Tifa.TifaCode.Cards.Basic;

public class StrikeTifa() : TifaCard(1, CardType.Attack,
    CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(3m, ValueProp.Move),
        new HitCountVar(2)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var ownerCreature = Owner?.Creature;

        if (ownerCreature != null && Owner?.Character is Character.Tifa tifa)
        {
            AudioHelper.PlayRandomAttack();
            
            int hitIndex = 0;
            tifa.DashTo(ownerCreature, play.Target, durationSeconds: 0.2F, distance: 300f, overrideAnim: "attack");
            // First swing at 0.167s
            await Task.Delay(167);
            SfxCmd.Play("res://Tifa/sfx/punch_swing_1.wav");

            // Begin attack command at 0.133s + 0.067s = 0.200s
            // Account for the swing sound already played.
            await Task.Delay(0);

            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .WithHitCount(DynamicVars.HitCount.IntValue)
                .FromCard(this, play)
                .Targeting(play.Target)
                .WithNoAttackerAnim()
                .WithWaitBeforeHit(0.033f, 0.033f)
                .WithHitVfxNode(target =>
                {
                    hitIndex++;

                    if (hitIndex == 1)
                    {
                        SfxCmd.Play("res://Tifa/sfx/punch_hit_1.wav");
                    }
                    else
                    {
                        SfxCmd.Play("res://Tifa/sfx/punch_swing_2.wav");
                        SfxCmd.Play("res://Tifa/sfx/punch_hit_2.wav");
                    }

                    tifa.PlayVfxOnTarget(
                        target,
                        "res://Tifa/scenes/vfx/hit_yellow.tscn",
                        "hit"
                    );

                    return null;
                })
                .Execute(choiceContext);
            await Task.Delay(100);
            await tifa.Retreat(ownerCreature, duration: 0.2F);
        }
        else
        {
            await CommonActions.CardAttack(
                this,
                play.Target,
                hitCount: DynamicVars.HitCount.IntValue
            )
            .WithHitFx(null, "res://Tifa/sfx/punch_hit_1.wav")
            .Execute(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1m);
    }
}