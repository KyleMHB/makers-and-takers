using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MakersAndTakers.GearOrigin;
using MakersAndTakers.Model;
using RimWorld;
using RimWorldDevTests;
using Verse;
using static MakersAndTakers.DevTests.GearKit;

namespace MakersAndTakers.DevTests;

// Ticket 01: the liked levels end to end. Expected values are the spec's defaults: liked +5% for fitting gear, -5% for
// off-side gear, nothing for neutral gear or a pawn without the precept. Each value is the same item on the same pawn with
// the belief against without it, so quality and stuff cancel out.
public sealed class LikedLevelsBatch : MakersBatch
{
    private const string P = "makers.liked.";
    private const string Canary = P + "canary", SelfMadeCrafted = P + "selfmade-crafted-bonus", SelfMadeLoot = P + "selfmade-loot-penalty",
        Gleaner = P + "gleaner-reverse", NoPrecept = P + "no-precept-no-change", Weapon = P + "weapon-accuracy",
        Uncraftable = P + "uncraftable-neutral", Relic = P + "relic-neutral", Bill = P + "bill-crafted-ours",
        CrafterLeaves = P + "crafter-leaves-still-ours", Reload = P + "reload-keeps-mark", SaveFile = P + "save-file-marks";

    public override string Id => "makers-liked";
    public override int RunAllOrder => 10;
    public override int SegmentCount => 2;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Canary, Levels.Mechanical, "the stat part is on all 11 judged stats, the origin comp is on gear defs with the right craftable flag, and the test colonist has an ideoligion"),
        new PlannedCase(SelfMadeCrafted, Levels.Mechanical, "Self-made liked: a flak vest made through the bill product step gives x1.05 sharp armour with a Gear origin line and tooltip line"),
        new PlannedCase(SelfMadeLoot, Levels.Mechanical, "Self-made liked: a flak vest generated as loot gives x0.95 sharp armour with a Gear origin line"),
        new PlannedCase(Gleaner, Levels.Mechanical, "Gleaner liked reverses both: crafted x0.95, loot x1.05; switching precepts takes effect on the next read"),
        new PlannedCase(NoPrecept, Levels.Mechanical, "no Gear origin precept: crafted and loot vests are unchanged and show no Gear origin line"),
        new PlannedCase(Weapon, Levels.Mechanical, "a wielded loot assault rifle: medium accuracy x0.95 for Self-made, x1.05 for Gleaner; the hover tooltip gives the multiplier"),
        new PlannedCase(Uncraftable, Levels.Mechanical, "a persona weapon (no recipe) is neutral: no change and no line for either belief, where a loot longsword changes"),
        new PlannedCase(Relic, Levels.Mechanical, "a relic revolver is neutral for either belief, even when marked ours"),
        new PlannedCase(Bill, Levels.PlayerWorkflow, "a colonist crafts tribalwear from a real bill; it is marked ours and gives x1.05 sharp armour for Self-made"),
        new PlannedCase(CrafterLeaves, Levels.Mechanical, "after its crafter leaves the colony the tribalwear is still ours and still x1.05"),
        new PlannedCase(Reload, Levels.Mechanical, "after save and load the crafted items are still ours (x1.05) and the loot vest still outside"),
        new PlannedCase(SaveFile, Levels.Mechanical, "the save holds the origin key once per marked item and never for unmarked ones"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        var sharp = Stat("ArmorRating_Sharp");

        if (index == 0)
        {
            var area = Kit.Area(ctx, 14, 10);
            yield return Wait.Ticks(1);
            var believer = Believer(ctx);
            var ideo = believer.Ideo;

            // ---- Canary ------------------------------------------------------------------------------------------------
            var c = ctx.Begin(Canary);
            c.Subject(believer);
            var missing = GearOriginSetup.JudgedStats.Where(n => DefDatabase<StatDef>.GetNamedSilentFail(n)?.parts?.Any(p => p is StatPart_GearOrigin) != true).ToList();
            var withoutQuality = GearOriginSetup.JudgedStats.Where(n => DefDatabase<StatDef>.GetNamedSilentFail(n)?.parts?.Any(p => p is StatPart_Quality) != true).ToList();
            c.Observe("statsMissingPart", string.Join(",", missing)).Observe("statsWithoutQuality", string.Join(",", withoutQuality));
            c.Step(missing.Count == 0, "every judged stat carries the Gear origin part");
            c.Step(withoutQuality.Count == 0, "every judged stat is one quality scales");
            CompProperties_GearOrigin Props(string def) => Kit.DefOrNull(def)?.GetCompProperties<CompProperties_GearOrigin>();
            c.Step(Props("Apparel_FlakVest")?.craftable == true && Props("Gun_AssaultRifle")?.craftable == true && Props("Apparel_TribalA")?.craftable == true,
                "flak vest, assault rifle and tribalwear carry the comp and are craftable");
            c.Step(Kit.DefOrNull("MeleeWeapon_PlasmaSwordBladelink") == null || Props("MeleeWeapon_PlasmaSwordBladelink")?.craftable == false,
                "the persona plasmasword carries the comp and is not craftable");
            c.Step(Kit.DefOrNull("Steel").GetCompProperties<CompProperties_GearOrigin>() == null, "steel is not gear and has no comp");
            c.Step(ideo != null, $"colonist {believer.LabelShort} has ideoligion {ideo?.name}");
            SetBelief(ctx, ideo, null);
            c.Conclude();

            var crafted = Craft(ctx, "Make_Apparel_FlakVest", believer);
            var loot = Loot(ctx, "Apparel_FlakVest");

            // ---- Self-made, crafted -------------------------------------------------------------------------------------
            c = ctx.Begin(SelfMadeCrafted);
            c.Subject(believer);
            Equip(believer, crafted);
            var m = Measure(ctx, c, ideo, crafted, sharp, SelfMadeLiked);
            if (Kit.Require(ctx, SelfMadeCrafted, (m.without > 0f, "the vest has positive sharp armour"), (Comp(crafted)?.mark == OriginMark.Ours, "the product step marked it ours")))
            {
                c.Expect("ratio", 1.05f).Expect("line", "Gear origin (Self-made, colony-made): x105%");
                c.Step(Near(m.ratio, 1.05f), "sharp armour is 5% higher");
                c.Step(OriginLine(m.explanation) == "Gear origin (Self-made, colony-made): x105%", "the breakdown names the belief and that the vest is colony-made");
                string vestTip = crafted.GetTooltip().text;
                c.Observe("vest.tooltip", vestTip);
                c.Step(vestTip.IndexOf("Gear origin (Self-made, colony-made): armor and insulation x105%", System.StringComparison.OrdinalIgnoreCase) >= 0, "the hover tooltip (Gear tab) gives the vest's multiplier");
                c.Conclude();
            }
            Unequip(believer, crafted);

            // ---- Self-made, loot ----------------------------------------------------------------------------------------
            c = ctx.Begin(SelfMadeLoot);
            c.Subject(believer);
            Equip(believer, loot);
            m = Measure(ctx, c, ideo, loot, sharp, SelfMadeLiked);
            if (Kit.Require(ctx, SelfMadeLoot, (m.without > 0f, "the vest has positive sharp armour"), (Comp(loot)?.mark == OriginMark.Unmarked, "the loot vest is unmarked")))
            {
                c.Expect("ratio", 0.95f);
                c.Step(Near(m.ratio, 0.95f), "sharp armour is 5% lower");
                c.Step(OriginLine(m.explanation) == "Gear origin (Self-made, made outside the colony): x95%", "the breakdown says it was made outside the colony");
                c.Conclude();
            }
            Unequip(believer, loot);

            // ---- Gleaner reverses ---------------------------------------------------------------------------------------
            c = ctx.Begin(Gleaner);
            c.Subject(believer);
            Equip(believer, crafted);
            SetBelief(ctx, ideo, SelfMadeLiked);
            float selfMadeRead = Read(crafted, sharp);
            var mc = Measure(ctx, c, ideo, crafted, sharp, GleanerLiked);
            c.Step(Near(selfMadeRead / mc.without, 1.05f) && Near(mc.ratio, 0.95f),
                "switching the same ideoligion from Self-made to Gleaner turns the crafted vest's +5% into -5% on the next read");
            c.Step(OriginLine(mc.explanation) == "Gear origin (Gleaner, colony-made): x95%", "the breakdown names Gleaner and colony-made");
            Unequip(believer, crafted);
            Equip(believer, loot);
            var ml = Measure(ctx, c, ideo, loot, sharp, GleanerLiked);
            c.Step(Near(ml.ratio, 1.05f), "the loot vest is 5% better");
            c.Step(OriginLine(ml.explanation) == "Gear origin (Gleaner, made outside the colony): x105%", "the breakdown names Gleaner and outside");
            Unequip(believer, loot);
            c.Conclude();

            // ---- No precept ---------------------------------------------------------------------------------------------
            c = ctx.Begin(NoPrecept);
            c.Subject(believer);
            foreach (var item in new[] { crafted, loot })
            {
                Equip(believer, item);
                SetBelief(ctx, ideo, null);
                float worn = Read(item, sharp);
                Unequip(believer, item);
                float unworn = Read(item, sharp);
                Equip(believer, item);
                string line = OriginLine(Explanation(item, sharp));
                c.Observe(item.ThingID + ".worn", worn).Observe(item.ThingID + ".unworn", unworn).Observe(item.ThingID + ".line", line ?? "none");
                c.Step(Near(worn, unworn) && line == null, $"{(item == crafted ? "crafted" : "loot")} vest: worn equals unworn, no Gear origin line");
                Unequip(believer, item);
            }
            c.Conclude();

            // ---- Weapon accuracy ----------------------------------------------------------------------------------------
            c = ctx.Begin(Weapon);
            c.Subject(believer);
            var rifle = Loot(ctx, "Gun_AssaultRifle");
            Equip(believer, rifle);
            var accuracy = Stat("AccuracyMedium");
            var ws = Measure(ctx, c, ideo, rifle, accuracy, SelfMadeLiked);
            var wg = Measure(ctx, c, ideo, rifle, accuracy, GleanerLiked);
            c.Step(believer.equipment.Primary == rifle, "the colonist wields the rifle");
            c.Step(Near(ws.ratio, 0.95f) && OriginLine(ws.explanation) != null, "Self-made: medium accuracy 5% lower, with a line");
            c.Step(Near(wg.ratio, 1.05f) && OriginLine(wg.explanation) != null, "Gleaner: medium accuracy 5% higher, with a line");
            string rifleTip = rifle.GetTooltip().text;
            c.Observe("rifle.tooltip", rifleTip);
            c.Step(rifleTip.IndexOf("Gear origin (Gleaner, made outside the colony): accuracy and damage x105%", System.StringComparison.OrdinalIgnoreCase) >= 0, "the hover tooltip (Gear tab) gives the weapon's multiplier");
            Unequip(believer, rifle);
            c.Conclude();

            // ---- Uncraftable --------------------------------------------------------------------------------------------
            c = ctx.Begin(Uncraftable);
            c.Subject(believer);
            if (Kit.DefOrNull("MeleeWeapon_PlasmaSwordBladelink") == null) c.EnvironmentUnavailable("Royalty is not loaded (no persona weapon)");
            else
            {
                var melee = Stat("MeleeWeapon_DamageMultiplier");
                var longsword = Loot(ctx, "MeleeWeapon_LongSword");
                Equip(believer, longsword);
                var ls = Measure(ctx, c, ideo, longsword, melee, SelfMadeLiked);
                c.Step(Near(ls.ratio, 0.95f), "a craftable loot longsword does 5% less damage for Self-made (the rule applies to melee weapons)");
                string dpsLine = OriginLine(Explanation(longsword, Stat("MeleeWeapon_AverageDPS")));
                c.Observe("longsword.dpsLine", dpsLine ?? "none");
                c.Step(string.Equals(dpsLine, "Gear origin (Self-made, made outside the colony): damage x95%, included in the damage above", System.StringComparison.OrdinalIgnoreCase), "the melee damage per second breakdown notes the multiplier");
                Unequip(believer, longsword);
                var persona = Loot(ctx, "MeleeWeapon_PlasmaSwordBladelink");
                Equip(believer, persona);
                c.Step(OriginOf(persona) == Origin.Neutral, "the persona plasmasword is judged neutral");
                foreach (var belief in new[] { SelfMadeLiked, GleanerLiked })
                {
                    var pm = Measure(ctx, c, ideo, persona, melee, belief);
                    c.Step(Near(pm.ratio, 1f) && OriginLine(pm.explanation) == null, $"{belief}: persona damage unchanged, no line");
                }
                Unequip(believer, persona);
                // The bond outlives the unequip; an unsaved weapon would leave a dangling reference in the save.
                persona.Destroy();
                c.Conclude();
            }

            // ---- Relic --------------------------------------------------------------------------------------------------
            c = ctx.Begin(Relic);
            c.Subject(believer);
            var relicPrecept = (Precept_Relic)PreceptMaker.MakePrecept(PreceptDefOf.IdeoRelic);
            // Setting ThingDef reads the precept's ideoligion, so add the precept first.
            ideo.AddPrecept(relicPrecept, init: true);
            relicPrecept.ThingDef = Kit.Def("Gun_Revolver");
            ctx.Setup($"Developer added a revolver relic precept to {ideo.name} and generated the relic");
            var relic = relicPrecept.GenerateRelic();
            Equip(believer, relic);
            c.Step(relic.StyleSourcePrecept == relicPrecept, "the revolver is the ideoligion's relic");
            var plain = Loot(ctx, "Gun_Revolver");
            Equip(believer, plain);
            var pr = Measure(ctx, c, ideo, plain, accuracy, SelfMadeLiked);
            c.Step(Near(pr.ratio, 0.95f), "a plain loot revolver is 5% less accurate for Self-made");
            Equip(believer, relic);
            var rs = Measure(ctx, c, ideo, relic, accuracy, SelfMadeLiked);
            c.Step(Near(rs.ratio, 1f) && OriginLine(rs.explanation) == null, "the unmarked relic is unchanged for Self-made, no line");
            Comp(relic).mark = OriginMark.Ours;
            ctx.Setup("Developer marked the relic ours");
            var rg = Measure(ctx, c, ideo, relic, accuracy, GleanerLiked);
            c.Step(Near(rg.ratio, 1f) && OriginLine(rg.explanation) == null, "marked ours, the relic is still unchanged for Gleaner, no line");
            Unequip(believer, relic);
            ideo.RemovePrecept(relicPrecept);
            c.Conclude();

            // ---- A real bill --------------------------------------------------------------------------------------------
            c = ctx.Begin(Bill);
            c.Subject(believer);
            SetBelief(ctx, ideo, null);
            var spot = Kit.Place(ctx, "CraftingSpot", area.CenterCell);
            var worker = Kit.Worker(ctx, area.CenterCell + new IntVec3(-3, 0, 0), WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
            var cloth = ThingMaker.MakeThing(ThingDefOf.Cloth);
            cloth.stackCount = 75;
            GenSpawn.Spawn(cloth, area.CenterCell + new IntVec3(3, 0, 0), map);
            var recipe = DefDatabase<RecipeDef>.GetNamed("Make_Apparel_TribalA");
            var bill = (Bill_Production)recipe.MakeNewBill();
            bill.repeatMode = BillRepeatModeDefOf.RepeatCount;
            bill.repeatCount = 1;
            bill.SetPawnRestriction(worker);
            ((IBillGiver)spot).BillStack.AddBill(bill);
            ctx.Setup($"Developer spawned 75 cloth and added a tribalwear bill (do 1, {worker.LabelShort} only) at the crafting spot");
            var tribalDef = Kit.Def("Apparel_TribalA");
            var before = new HashSet<int>(AllOnMap(map).Where(t => t.def == tribalDef).Select(t => t.thingIDNumber));
            Thing tribal = null;
            var made = Wait.Until(() => (tribal = AllOnMap(map).FirstOrDefault(t => t.def == tribalDef && !before.Contains(t.thingIDNumber))) != null, 40000);
            yield return made;
            if (made.TimedOut || tribal == null)
            {
                c.WorkflowInconclusive("no tribalwear was made within 40000 ticks",
                    (worker.Spawned && !worker.Downed, "the worker stood ready"), (cloth.Spawned || cloth.Destroyed, "cloth was available"));
                ctx.Begin(CrafterLeaves).Blocked("no crafted tribalwear", Bill);
            }
            else
            {
                if (tribal.Spawned) tribal.DeSpawn();
                Equip(believer, tribal);
                var mt = Measure(ctx, c, ideo, tribal, sharp, SelfMadeLiked);
                c.Step(Comp(tribal)?.mark == OriginMark.Ours, $"{worker.LabelShort} crafted the tribalwear and it is marked ours");
                c.Step(mt.without > 0f && Near(mt.ratio, 1.05f), "worn by a Self-made colonist its sharp armour is 5% higher");
                c.Conclude();

                // ---- The crafter leaves --------------------------------------------------------------------------------
                var leave = ctx.Begin(CrafterLeaves);
                leave.Subject(believer);
                var other = Find.FactionManager.AllFactions.FirstOrDefault(f => !f.IsPlayer && !f.def.hidden && f.def.humanlikeFaction && !f.HostileTo(Faction.OfPlayer))
                    ?? Find.FactionManager.AllFactions.First(f => !f.IsPlayer && !f.def.hidden && f.def.humanlikeFaction);
                worker.DeSpawn();
                Find.WorldPawns.PassToWorld(worker);
                worker.SetFaction(other);
                ctx.Setup($"Developer moved crafter {worker.LabelShort} off the map to faction {other.Name}");
                var ma = Measure(ctx, leave, ideo, tribal, sharp, SelfMadeLiked);
                leave.Step(worker.Faction != Faction.OfPlayer, "the crafter is no longer in the colony");
                leave.Step(Comp(tribal)?.mark == OriginMark.Ours && Near(ma.ratio, 1.05f), "the tribalwear is still ours and still 5% better");
                leave.Conclude();
                ctx.Remember("tribal", tribal.thingIDNumber.ToString());
            }

            // ---- Into the save ------------------------------------------------------------------------------------------
            Equip(believer, crafted);
            var second = map.mapPawns.FreeColonistsSpawned.First(p => p != believer);
            Equip(second, loot);
            SetBelief(ctx, ideo, SelfMadeLiked);
            ctx.Remember("believer", believer.thingIDNumber.ToString());
            ctx.Remember("crafted", crafted.thingIDNumber.ToString());
            ctx.Remember("loot", loot.thingIDNumber.ToString());
            ctx.Remember("crafted.read", Read(crafted, sharp).ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            int marked = AllOnMap(map).Count(t => Comp(t) != null && Comp(t).mark != OriginMark.Unmarked);
            ctx.Remember("marked", marked.ToString());
            yield return Wait.Reload();
            yield break;
        }

        if (index == 1)
        {
            var c = ctx.Begin(Reload);
            var believer = ById(map, ctx.Recall("believer")) as Pawn;
            var crafted = ById(map, ctx.Recall("crafted"));
            var loot = ById(map, ctx.Recall("loot"));
            var tribal = ctx.Recall("tribal") == null ? null : ById(map, ctx.Recall("tribal"));
            if (believer == null || crafted == null || loot == null) { c.SetupFailed("a remembered pawn or item is missing after the load"); }
            else
            {
                c.Subject(believer);
                var ideo = believer.Ideo;
                c.Step(BeliefCache.Of(believer) == Belief.SelfMadeLiked, "the colonist still holds Self-made liked");
                c.Step(Near(Read(crafted, sharp), ctx.RecallFloat("crafted.read")), "the worn crafted vest reads the same as before the save");
                c.Step(Comp(crafted)?.mark == OriginMark.Ours && OriginOf(crafted) == Origin.Ours, "the crafted vest is still marked ours");
                c.Step(Comp(loot)?.mark == OriginMark.Unmarked && OriginOf(loot) == Origin.Outside, "the loot vest is still outside");
                if (tribal != null) c.Step(Comp(tribal)?.mark == OriginMark.Ours, "the tribalwear whose crafter left is still ours");
                else c.Note("no tribalwear was crafted, so its reload check is not covered");
                var m = Measure(ctx, c, ideo, crafted, sharp, SelfMadeLiked);
                c.Step(Near(m.ratio, 1.05f), "the crafted vest still gives 5% more sharp armour");
                c.Conclude();
            }

            var f = ctx.Begin(SaveFile);
            var evidence = Path.Combine(GenFilePaths.SaveDataFolderPath, Harness.Settings.EvidenceFolder);
            var save = new DirectoryInfo(evidence).GetFiles("*.rws", SearchOption.AllDirectories).OrderByDescending(x => x.LastWriteTimeUtc).FirstOrDefault();
            if (save == null) { f.SetupFailed("no save file found under " + evidence); yield break; }
            string text = File.ReadAllText(save.FullName);
            int keys = Regex.Matches(text, "<makersAndTakersOrigin>").Count;
            int marked = int.Parse(ctx.Recall("marked"));
            f.Observe("save", save.Name).Observe("originKeys", keys).Expect("originKeys", marked);
            f.Step(keys == marked, $"the save holds the origin key {marked} times, once per marked item");
            f.Step(!text.Contains("CompProperties_GearOrigin") && !Regex.IsMatch(text, @"Class=""MakersAndTakers\.(?!GearOrigin\.GameComponent_ExistingGear"")"), "the save names no mod class besides the existing-gear game component");
            f.Conclude();
        }
    }
}
