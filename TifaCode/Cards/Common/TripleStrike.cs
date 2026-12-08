using BaseLib.Extensions;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Tifa.TifaCode.Extensions;

namespace Tifa.TifaCode.Cards.Common;

public class TripleStrike() : TifaCard(1, CardType.Attack,
    CardRarity.Common, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(2m, ValueProp.Move),
        new HitCountVar(3)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var ownerCreature = Owner?.Creature;

        CenterCardCinematic.Start(RunManager.Instance.NetService.NetId);

        if (ownerCreature != null && Owner?.Character is Character.Tifa tifa)
        {
            AudioHelper.PlayRandomAttack();

            int hitIndex = 0;
            Creature? currentTarget = null;

            tifa.DashTo(
                ownerCreature,
                play.Target,
                durationSeconds: 0.2f,
                distance: 300f,
                overrideAnim: "sonic_combo"
            );

            await Task.Delay(167);

            SfxCmd.Play("res://Tifa/sfx/punch_swing_1.wav");

            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .WithHitCount(DynamicVars.HitCount.IntValue)
                .FromCard(this, play)
                .Targeting(play.Target)
                .WithNoAttackerAnim()
                .WithWaitBeforeHit(0.033f, 0.033f)
                .WithHitVfxNode(target =>
                {
                    currentTarget = target;
                    hitIndex++;
                    return null;
                })
                .BeforeDamage(async () =>
                {
                    if (currentTarget == null)
                        return;

                    if (hitIndex == 3)
                    {
                        await Task.Delay(167);

                        AudioHelper.PlayRandomLastHit();
                        SfxCmd.Play("res://Tifa/sfx/kick_up.wav");
                        SfxCmd.Play("res://Tifa/sfx/kick_critical_3.wav");
                    }
                    else if (hitIndex == 2)
                    {
                        SfxCmd.Play("res://Tifa/sfx/punch_swing_2.wav");
                        SfxCmd.Play("res://Tifa/sfx/punch_hit_2.wav");
                    }
                    else
                    {
                        SfxCmd.Play("res://Tifa/sfx/punch_hit_1.wav");
                    }

                    tifa.PlayVfxOnTarget(
                        currentTarget,
                        "res://Tifa/scenes/vfx/hit_yellow.tscn",
                        "hit"
                    );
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

        CenterCardCinematic.End(RunManager.Instance.NetService.NetId);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1m);
    }
}
