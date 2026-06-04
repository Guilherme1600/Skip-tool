using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;

namespace SKIPA
{
    // ─────────────────────────────────────────────
    //  MOD SETTINGS
    // ─────────────────────────────────────────────
    public class SKIPASettings : ModSettings
    {
        public int    immigrantCount        = 5;
        public string xenotypeMode          = "colony";
        public List<string> customXenotypes = new List<string>();
        public float  fastTimeMultiplier    = 2f;
        public bool   fastTimeEnabled       = false;

        // FastTime scaling toggles
        public bool   scaleMovement         = true;
        public bool   scaleAimingReload     = true;
        public bool   scaleMelee            = true;
        public bool   scaleWork             = true;
        public bool   scaleNeeds            = true;
        public bool   scaleHealth           = true;
        public bool   scalePlants           = true;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref immigrantCount,     "immigrantCount",     5);
            Scribe_Values.Look(ref xenotypeMode,       "xenotypeMode",       "colony");
            Scribe_Values.Look(ref fastTimeMultiplier, "fastTimeMultiplier", 2f);
            Scribe_Values.Look(ref fastTimeEnabled,    "fastTimeEnabled",    false);
            Scribe_Values.Look(ref scaleMovement,      "scaleMovement",      true);
            Scribe_Values.Look(ref scaleAimingReload,  "scaleAimingReload",  true);
            Scribe_Values.Look(ref scaleMelee,         "scaleMelee",         true);
            Scribe_Values.Look(ref scaleWork,          "scaleWork",          true);
            Scribe_Values.Look(ref scaleNeeds,         "scaleNeeds",         true);
            Scribe_Values.Look(ref scaleHealth,        "scaleHealth",        true);
            Scribe_Values.Look(ref scalePlants,        "scalePlants",        true);
            Scribe_Collections.Look(ref customXenotypes, "customXenotypes",  LookMode.Value);
            if (customXenotypes == null) customXenotypes = new List<string>();
            base.ExposeData();
        }
    }

    // ─────────────────────────────────────────────
    //  MOD ENTRY POINT
    // ─────────────────────────────────────────────
    public class SKIPAMod : Mod
    {
        public static SKIPASettings Settings;
        private string immigrantCountBuffer;
        private Vector2 xenoScrollPos;

        public SKIPAMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<SKIPASettings>();
            // Patch manually so missing methods don't crash the mod
            SKIPAHarmonyPatches.ApplyAll();
        }

        public override string SettingsCategory() => "SKIPA";

        private Vector2 settingsScrollPos;

        public override void DoSettingsWindowContents(Rect inRect)
        {
            // Total estimated height of all content
            float totalH = 600f + (Settings.xenotypeMode == "custom"
                ? Mathf.Min(DefDatabase<XenotypeDef>.AllDefsListForReading.Count * 28f, 200f)
                : 0f);

            Rect viewRect = new Rect(0f, 0f, inRect.width - 20f, totalH);
            Widgets.BeginScrollView(inRect, ref settingsScrollPos, viewRect);

            var listing = new Listing_Standard();
            listing.Begin(viewRect);

            // ── Immigrants ─────────────────────────
            listing.Label("SKIPA_ImmigrantCount".Translate());
            listing.Gap(4f);
            if (immigrantCountBuffer == null)
                immigrantCountBuffer = Settings.immigrantCount.ToString();
            immigrantCountBuffer = listing.TextEntryLabeled("SKIPA_ImmigrantCountLabel".Translate() + "  ", immigrantCountBuffer);
            if (int.TryParse(immigrantCountBuffer, out int parsed) && parsed > 0)
                Settings.immigrantCount = parsed;

            listing.Gap(12f);
            listing.Label("SKIPA_XenotypeModeLabel".Translate());
            listing.Gap(4f);
            if (listing.RadioButton("SKIPA_XenoColony".Translate(), Settings.xenotypeMode == "colony")) Settings.xenotypeMode = "colony";
            if (listing.RadioButton("SKIPA_XenoRandom".Translate(), Settings.xenotypeMode == "random")) Settings.xenotypeMode = "random";
            if (listing.RadioButton("SKIPA_XenoCustom".Translate(), Settings.xenotypeMode == "custom")) Settings.xenotypeMode = "custom";

            if (Settings.xenotypeMode == "custom")
            {
                listing.Gap(8f);
                listing.Label("SKIPA_CustomXenoTitle".Translate());
                var allXenotypes   = DefDatabase<XenotypeDef>.AllDefsListForReading;
                float scrollHeight = allXenotypes.Count * 28f;
                Rect scrollRect    = listing.GetRect(Mathf.Min(scrollHeight + 8f, 200f));
                Rect contentRect   = new Rect(0f, 0f, scrollRect.width - 20f, scrollHeight);
                Widgets.BeginScrollView(scrollRect, ref xenoScrollPos, contentRect);
                float y = 0f;
                foreach (var xeno in allXenotypes)
                {
                    bool sel = Settings.customXenotypes.Contains(xeno.defName);
                    bool nv  = sel;
                    Widgets.CheckboxLabeled(new Rect(0f, y, contentRect.width, 24f), xeno.label.CapitalizeFirst(), ref nv);
                    if (nv != sel) { if (nv) Settings.customXenotypes.Add(xeno.defName); else Settings.customXenotypes.Remove(xeno.defName); }
                    y += 28f;
                }
                Widgets.EndScrollView();
            }

            // ── Fast Time ──────────────────────────
            listing.Gap(16f);
            listing.GapLine();
            listing.Gap(8f);
            listing.Label("SKIPA_FastTimeHeader".Translate());
            listing.Gap(6f);
            listing.Label("SKIPA_FastTimeMultiplierLabel".Translate(Settings.fastTimeMultiplier.ToString("0.0") + "x"));
            Settings.fastTimeMultiplier = listing.Slider(Settings.fastTimeMultiplier, 1f, 50f);
            Settings.fastTimeMultiplier = (float)Math.Round(Settings.fastTimeMultiplier, 1);
            listing.Gap(4f);
            listing.Label("SKIPA_FastTimeNote".Translate());

            // ── Scaling toggles ────────────────────
            listing.Gap(12f);
            listing.GapLine();
            listing.Gap(8f);
            listing.Label("SKIPA_ScalingToggles".Translate());
            listing.Gap(6f);
            listing.CheckboxLabeled("SKIPA_ScaleMovement".Translate(),     ref Settings.scaleMovement,     "SKIPA_ScaleMovementTip".Translate());
            listing.Gap(2f);
            listing.CheckboxLabeled("SKIPA_ScaleAimingReload".Translate(), ref Settings.scaleAimingReload, "SKIPA_ScaleAimingReloadTip".Translate());
            listing.Gap(2f);
            listing.CheckboxLabeled("SKIPA_ScaleMelee".Translate(),        ref Settings.scaleMelee,        "SKIPA_ScaleMeleeTip".Translate());
            listing.Gap(2f);
            listing.CheckboxLabeled("SKIPA_ScaleWork".Translate(),         ref Settings.scaleWork,         "SKIPA_ScaleWorkTip".Translate());
            listing.Gap(2f);
            listing.CheckboxLabeled("SKIPA_ScaleNeeds".Translate(),        ref Settings.scaleNeeds,        "SKIPA_ScaleNeedsTip".Translate());
            listing.Gap(2f);
            listing.CheckboxLabeled("SKIPA_ScaleHealth".Translate(),       ref Settings.scaleHealth,       "SKIPA_ScaleHealthTip".Translate());
            listing.Gap(2f);
            listing.CheckboxLabeled("SKIPA_ScalePlants".Translate(),       ref Settings.scalePlants,       "SKIPA_ScalePlantsTip".Translate());

            listing.Gap(12f);
            listing.Label("SKIPA_SettingsNote".Translate());
            listing.End();
            Widgets.EndScrollView();
            Settings.Write();
        }
    }

    // ─────────────────────────────────────────────
    //  ALL HARMONY PATCHES — applied manually so
    //  a missing method never crashes the mod
    // ─────────────────────────────────────────────
    public static class SKIPAHarmonyPatches
    {
        static Harmony harmony;

        public static void ApplyAll()
        {
            harmony = new Harmony("skipa.mod");

            // GenDate transpiler (via separate static constructor — safe)
            // Done in SKIPAFastTimePatcher below

            // Needs
            TryPostfix(typeof(Need_Food),   "get_FoodFallPerTickAssumingCategory", nameof(Postfix_Float_Divide));
            TryPostfix(typeof(Need_Rest),   "get_RestFallPerTick",                 nameof(Postfix_Float_Divide));
            TryPostfix(typeof(Need),        "get_FallPerInterval",                 nameof(Postfix_Float_Divide));

            // Health
            TryPostfix(typeof(HediffComp_SeverityPerDay),  "get_SeverityChangePerDay", nameof(Postfix_Float_Divide));
            TryPostfix(typeof(HediffComp_Immunizable),     "get_SeverityChangePerDay", nameof(Postfix_Float_Divide));

            // Plants
            TryPostfix(typeof(Plant), "get_GrowthRate", nameof(Postfix_Float_Multiply_Plants));

            // Work speed
            TryPostfix(typeof(StatWorker), "GetValueUnfinalized", nameof(Postfix_WorkStat));

            // Movement — patch directly on Pawn_PathFollower so ALL pawns
            // (drafted or not, player or AI) move faster in real time
            TryPostfixByName("Pawn_PathFollower", "get_NextCellCostTotal", nameof(Postfix_MoveCost));
            TryPostfixByName("Pawn_PathFollower", "get_NextCellCostLeft",  nameof(Postfix_MoveCost));

            // ── Health & hediffs ───────────────────
            // All SeverityChangePerDay — covers anesthesia, infections, diseases, addictions
            TryPostfix(typeof(HediffComp_SeverityPerDay),    "get_SeverityChangePerDay",      nameof(Postfix_Float_Multiply));
            // Immunity gain — faster when FastTime on
            TryPostfix(typeof(HediffComp_Immunizable),       "get_SeverityChangePerDay",      nameof(Postfix_Float_Multiply));
            TryPostfix(typeof(HediffComp_Immunizable),       "get_ImmunityChangePerTick",     nameof(Postfix_Float_Multiply));
            // Bleeding — hemorragia passa mais depressa proporcionalmente
            TryPostfix(typeof(Hediff_Injury),                "get_BleedRate",                 nameof(Postfix_Float_Multiply));
            // Tend duration — curativo/anestesia dura proporcionalmente menos ticks
            TryPostfix(typeof(HediffComp_TendDuration),      "get_TendTicksLeft",             nameof(Postfix_Int_Divide));
            // Pregnancy — looked up at runtime to avoid compile errors if class missing
            TryPostfixByName("HediffComp_Pregnant", "get_GestationProgressPerDay", nameof(Postfix_Float_Multiply));
            TryPostfixByName("Hediff_Pregnant",      "get_GestationProgressPerDay", nameof(Postfix_Float_Multiply));
            // Drug tolerance/addiction severity
            TryPostfix(typeof(HediffComp_DrugEffectFactor),  "get_SeverityChangePerDay",      nameof(Postfix_Float_Multiply));
        }

        static void TryPostfixByName(string typeName, string methodName, string patchName)
        {
            try
            {
                var type = AccessTools.TypeByName(typeName);
                if (type == null) return; // silently skip if type doesn't exist
                TryPostfix(type, methodName, patchName);
            }
            catch { }
        }

        static void TryPostfix(Type type, string methodName, string patchName)
        {
            try
            {
                var original = AccessTools.Method(type, methodName);
                if (original == null) { Log.Warning($"[SKIPA] Could not find {type.Name}.{methodName} — skipping."); return; }
                var mi2 = typeof(SKIPAHarmonyPatches).GetMethod(
                    patchName, BindingFlags.Static | BindingFlags.NonPublic);
                var postfix = new HarmonyMethod(mi2);
                harmony.Patch(original, postfix: postfix);
            }
            catch (Exception e)
            {
                Log.Warning($"[SKIPA] Could not patch {type.Name}.{methodName}: {e.Message}");
            }
        }

        // ── Postfix helpers ───────────────────────
        static void Postfix_Float_Divide(ref float __result)
        {
            if (SKIPAMod.Settings.fastTimeEnabled && SKIPAMod.Settings.scaleNeeds)
                __result /= SKIPAMod.Settings.fastTimeMultiplier;
        }

        static void Postfix_Float_Multiply(ref float __result)
        {
            if (SKIPAMod.Settings.fastTimeEnabled && SKIPAMod.Settings.scaleHealth)
                __result *= SKIPAMod.Settings.fastTimeMultiplier;
        }

        static void Postfix_Float_Multiply_Plants(ref float __result)
        {
            if (SKIPAMod.Settings.fastTimeEnabled && SKIPAMod.Settings.scalePlants)
                __result *= SKIPAMod.Settings.fastTimeMultiplier;
        }

        static void Postfix_Int_Divide(ref int __result)
        {
            if (SKIPAMod.Settings.fastTimeEnabled)
                __result = Mathf.Max(1, Mathf.RoundToInt(__result / SKIPAMod.Settings.fastTimeMultiplier));
        }

        // Movement cost — lower cost = pawn reaches next cell faster = moves faster
        // This works for ALL pawns regardless of draft state
        static void Postfix_MoveCost(ref float __result)
        {
            if (!SKIPAMod.Settings.fastTimeEnabled) return;
            if (!SKIPAMod.Settings.scaleMovement) return;
            __result /= SKIPAMod.Settings.fastTimeMultiplier;
        }

        static readonly FieldInfo statField = typeof(StatWorker)
            .GetField("stat", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        // Stats that are SPEEDS — multiply to go faster
        static readonly HashSet<string> workStats = new HashSet<string>
        {
            // Work speeds
            "WorkSpeedGlobal", "GeneralLaborSpeed", "ConstructionSpeed",
            "MiningSpeed", "PlantWorkSpeed", "SmoothingSpeed", "CookSpeed",
            "ResearchSpeed", "AnimalGatherSpeed", "SmithingSpeed",
            "TailorsWorkSpeedFactor", "ButcheryFleshSpeed", "ButcheryMechanoidSpeed",
            // Movement speed
            "MoveSpeed", "GlobalLearningFactor",
            // Combat speeds (higher = faster/better)
            "MeleeHitChance", "MeleeWeapon_DamageMultiplier",
            "ShootingAccuracyPawn", "ShootingAccuracyTurret",
            // Medical speeds
            "MedicalTendSpeed", "MedicalTendQuality", "MedicalSurgerySuccessChance",
            // Animal
            "TameAnimalChance", "TrainAnimalChance",
            // Misc
            "CarryingCapacity", "UnskilledLaborSpeed"
        };

        // Stats that are DELAYS/COOLDOWNS — divide to go faster
        static readonly HashSet<string> cooldownStats = new HashSet<string>
        {
            "AimingDelayFactor",            // aiming time — lower = faster aim
            "RangedWeapon_Cooldown",        // reload/cooldown time — lower = faster reload
            "MeleeWeapon_CooldownMultiplier" // melee swing cooldown — lower = faster attacks
        };

        static void Postfix_WorkStat(StatRequest req, ref float __result, StatWorker __instance)
        {
            if (!SKIPAMod.Settings.fastTimeEnabled) return;
            var statDef = statField?.GetValue(__instance) as StatDef;
            if (statDef == null) return;
            var s = SKIPAMod.Settings;
            float m = s.fastTimeMultiplier;

            if (workStats.Contains(statDef.defName))
            {
                // Movement
                if (statDef.defName == "MoveSpeed" && !s.scaleMovement) return;
                // Work
                bool isWork = statDef.defName != "MoveSpeed";
                if (isWork && !s.scaleWork) return;
                __result *= m;
            }
            else if (cooldownStats.Contains(statDef.defName))
            {
                // Aiming/reload
                bool isAim = statDef.defName == "AimingDelayFactor" || statDef.defName == "RangedWeapon_Cooldown";
                if (isAim && !s.scaleAimingReload) return;
                // Melee
                bool isMelee = statDef.defName == "MeleeWeapon_CooldownMultiplier";
                if (isMelee && !s.scaleMelee) return;
                __result /= m;
            }
        }
    }

    // ─────────────────────────────────────────────
    //  FAST TIME CONSTANTS
    // ─────────────────────────────────────────────
    public static class FastTimeConstants
    {
        public static float M() => SKIPAMod.Settings.fastTimeEnabled ? SKIPAMod.Settings.fastTimeMultiplier : 1f;

        public static int   TicksPerDayInt()      => Mathf.Max(1, Mathf.RoundToInt(60000f   / M()));
        public static long  TicksPerDayLong()     => (long)TicksPerDayInt();
        public static float TicksPerDayFloat()    => (float)TicksPerDayInt();
        public static int   TicksPerHourInt()     => Mathf.Max(1, Mathf.RoundToInt(2500f    / M()));
        public static long  TicksPerHourLong()    => (long)TicksPerHourInt();
        public static float TicksPerHourFloat()   => (float)TicksPerHourInt();
        public static int   TicksPerTwelfthInt()  => Mathf.Max(1, Mathf.RoundToInt(300000f  / M()));
        public static long  TicksPerTwelfthLong() => (long)TicksPerTwelfthInt();
        public static float TicksPerTwelfthFloat()=> (float)TicksPerTwelfthInt();
        public static int   TicksPerQuadrumInt()  => Mathf.Max(1, Mathf.RoundToInt(900000f  / M()));
        public static long  TicksPerQuadrumLong() => (long)TicksPerQuadrumInt();
        public static float TicksPerQuadrumFloat()=> (float)TicksPerQuadrumInt();
        public static int   TicksPerYearInt()     => Mathf.Max(1, Mathf.RoundToInt(3600000f / M()));
        public static long  TicksPerYearLong()    => (long)TicksPerYearInt();
        public static float TicksPerYearFloat()   => (float)TicksPerYearInt();
        public static long  TicksPerDecadeLong()  => (long)TicksPerYearInt() * 10L;
    }

    // ─────────────────────────────────────────────
    //  GENDATE TRANSPILER
    // ─────────────────────────────────────────────
    [StaticConstructorOnStartup]
    public static class SKIPAFastTimePatcher
    {
        static readonly string[] skipMethods = {
            "DaysPassedFloat", "DaysPassedSinceSettleFloat",
            "YearsPassedFloat", "TicksToPeriod", "DaysPassedInt"
        };

        static SKIPAFastTimePatcher()
        {
            var harmony = new Harmony("skipa.fasttime.gendate");
            var genDateType = AccessTools.TypeByName("GenDate");
            if (genDateType == null) { Log.Error("[SKIPA] GenDate not found."); return; }

            foreach (var m in genDateType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance))
            {
                if (skipMethods.Contains(m.Name)) continue;
                if (m.IsAbstract || m.IsGenericMethod) continue;
                if (m.DeclaringType != genDateType) continue;
                try
                {
                    var mi = typeof(SKIPAFastTimePatcher).GetMethod(
                        nameof(Transpiler), BindingFlags.Static | BindingFlags.NonPublic);
                    harmony.Patch(m, transpiler: new HarmonyMethod(mi));
                }
                catch (Exception ex)
                {
                    Log.Warning($"[SKIPA] GenDate.{m.Name}: {ex.Message}");
                }
            }
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var m_DayInt    = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerDayInt));
            var m_DayLong   = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerDayLong));
            var m_DayFloat  = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerDayFloat));
            var m_HourInt   = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerHourInt));
            var m_HourLong  = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerHourLong));
            var m_HourFloat = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerHourFloat));
            var m_TwInt     = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerTwelfthInt));
            var m_TwLong    = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerTwelfthLong));
            var m_TwFloat   = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerTwelfthFloat));
            var m_QInt      = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerQuadrumInt));
            var m_QLong     = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerQuadrumLong));
            var m_QFloat    = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerQuadrumFloat));
            var m_YInt      = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerYearInt));
            var m_YLong     = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerYearLong));
            var m_YFloat    = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerYearFloat));
            var m_DecLong   = AccessTools.Method(typeof(FastTimeConstants), nameof(FastTimeConstants.TicksPerDecadeLong));

            foreach (var ci in instructions)
            {
                if (ci.opcode == OpCodes.Ldc_I4 && ci.operand is int iv)
                {
                    switch (iv)
                    {
                        case 60000:   yield return new CodeInstruction(OpCodes.Call, m_DayInt);  continue;
                        case 2500:    yield return new CodeInstruction(OpCodes.Call, m_HourInt); continue;
                        case 300000:  yield return new CodeInstruction(OpCodes.Call, m_TwInt);   continue;
                        case 900000:  yield return new CodeInstruction(OpCodes.Call, m_QInt);    continue;
                        case 3600000: yield return new CodeInstruction(OpCodes.Call, m_YInt);    continue;
                    }
                }
                else if (ci.opcode == OpCodes.Ldc_I8 && ci.operand is long lv)
                {
                    switch (lv)
                    {
                        case 60000L:    yield return new CodeInstruction(OpCodes.Call, m_DayLong);  continue;
                        case 2500L:     yield return new CodeInstruction(OpCodes.Call, m_HourLong); continue;
                        case 300000L:   yield return new CodeInstruction(OpCodes.Call, m_TwLong);   continue;
                        case 900000L:   yield return new CodeInstruction(OpCodes.Call, m_QLong);    continue;
                        case 3600000L:  yield return new CodeInstruction(OpCodes.Call, m_YLong);    continue;
                        case 36000000L: yield return new CodeInstruction(OpCodes.Call, m_DecLong);  continue;
                    }
                }
                else if (ci.opcode == OpCodes.Ldc_R4 && ci.operand is float fv)
                {
                    if      (Math.Abs(fv - 60000f)   < 0.001f) { yield return new CodeInstruction(OpCodes.Call, m_DayFloat);  continue; }
                    else if (Math.Abs(fv - 2500f)    < 0.001f) { yield return new CodeInstruction(OpCodes.Call, m_HourFloat); continue; }
                    else if (Math.Abs(fv - 300000f)  < 0.001f) { yield return new CodeInstruction(OpCodes.Call, m_TwFloat);   continue; }
                    else if (Math.Abs(fv - 900000f)  < 0.001f) { yield return new CodeInstruction(OpCodes.Call, m_QFloat);    continue; }
                    else if (Math.Abs(fv - 3600000f) < 0.001f) { yield return new CodeInstruction(OpCodes.Call, m_YFloat);    continue; }
                }
                yield return ci;
            }
        }
    }

    // ─────────────────────────────────────────────
    //  TIME SKIP
    // ─────────────────────────────────────────────
    public static class SKIPATimeSkipper
    {
        public static void SkipTicks(int ticks, string label)
        {
            if (Current.Game == null) return;
            TimeSpeed prev = Find.TickManager.CurTimeSpeed;
            Find.TickManager.Pause();
            int target = Find.TickManager.TicksGame + ticks;
            while (Find.TickManager.TicksGame < target)
                Find.TickManager.DoSingleTick();
            Find.TickManager.CurTimeSpeed = prev;
            Messages.Message("SKIPA_SkipDone".Translate(label), MessageTypeDefOf.NeutralEvent);
        }

        public static void SkipAgeOnly(int ticks, string label)
        {
            if (Current.Game == null) return;
            var map = Find.CurrentMap;
            if (map == null) return;
            Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + ticks);
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (pawn.RaceProps != null && pawn.RaceProps.IsFlesh && pawn.ageTracker != null)
                {
                    pawn.ageTracker.AgeBiologicalTicks    += ticks;
                    pawn.ageTracker.AgeChronologicalTicks += ticks;
                }
            }
            Messages.Message("SKIPA_AgeSkipDone".Translate(label), MessageTypeDefOf.NeutralEvent);
        }
    }

    // ─────────────────────────────────────────────
    //  MAIN TAB WINDOW
    // ─────────────────────────────────────────────
    public class MainTabWindow_SKIPA : MainTabWindow
    {
        public static bool ageOnlyMode = false;

        public override Vector2 RequestedTabSize => new Vector2(620f, 110f);

        public override void DoWindowContents(Rect inRect)
        {
            float btnSize    = 64f;
            float spacing    = 8f;
            float totalWidth = 8 * btnSize + 7 * spacing;
            float startX     = (inRect.width - totalWidth) / 2f;
            float y          = (inRect.height - btnSize) / 2f;

            DrawSkipButton(startX + 0 * (btnSize + spacing), y, btnSize, "1d",        "SKIPA_Skip1DayTip",   () => DoSkip(GenDate.TicksPerDay,       "1 " + "SKIPA_Day".Translate()));
            DrawSkipButton(startX + 1 * (btnSize + spacing), y, btnSize, "week",      "SKIPA_SkipWeekTip",   () => DoSkip(GenDate.TicksPerDay * 5,   "1 " + "SKIPA_Week".Translate()));
            DrawSkipButton(startX + 2 * (btnSize + spacing), y, btnSize, "month",     "SKIPA_SkipMonthTip",  () => DoSkip(GenDate.TicksPerDay * 15,  "1 " + "SKIPA_Month".Translate()));
            DrawSkipButton(startX + 3 * (btnSize + spacing), y, btnSize, "1y",        "SKIPA_Skip1YearTip",  () => DoSkip(GenDate.TicksPerDay * 60,  "1 " + "SKIPA_Year".Translate()));
            DrawSkipButton(startX + 4 * (btnSize + spacing), y, btnSize, "10y",       "SKIPA_Skip10YearTip", () => DoSkip(GenDate.TicksPerDay * 600, "10 " + "SKIPA_Years".Translate()));
            DrawSkipButton(startX + 5 * (btnSize + spacing), y, btnSize, "imigrante", "SKIPA_ImmigrantTip",  SpawnImmigrants);

            DrawToggleButton(startX + 6 * (btnSize + spacing), y, btnSize,
                "age", ageOnlyMode,
                "SKIPA_AgeOnlyActive".Translate(), "SKIPA_AgeOnlyInactive".Translate(),
                new Color(1f, 0.85f, 0.1f), () => ageOnlyMode = !ageOnlyMode);

            DrawToggleButton(startX + 7 * (btnSize + spacing), y, btnSize,
                "fasttime", SKIPAMod.Settings.fastTimeEnabled,
                "SKIPA_FastTimeActive".Translate(SKIPAMod.Settings.fastTimeMultiplier.ToString("0.0")),
                "SKIPA_FastTimeInactive".Translate(SKIPAMod.Settings.fastTimeMultiplier.ToString("0.0")),
                new Color(0.3f, 0.8f, 1f),
                () =>
                {
                    SKIPAMod.Settings.fastTimeEnabled = !SKIPAMod.Settings.fastTimeEnabled;
                    SKIPAMod.Settings.Write();
                    Messages.Message(
                        SKIPAMod.Settings.fastTimeEnabled
                            ? "SKIPA_FastTimeOn".Translate(SKIPAMod.Settings.fastTimeMultiplier.ToString("0.0"))
                            : "SKIPA_FastTimeOff".Translate(),
                        MessageTypeDefOf.NeutralEvent);
                });
        }

        private void DoSkip(int ticks, string label)
        {
            if (ageOnlyMode) SKIPATimeSkipper.SkipAgeOnly(ticks, label);
            else             SKIPATimeSkipper.SkipTicks(ticks, label);
        }

        private void DrawSkipButton(float x, float y, float size, string texName, string tipKey, Action onClick)
        {
            var tex  = ContentFinder<Texture2D>.Get("UI/SKIPA/" + texName, false);
            var rect = new Rect(x, y, size, size);
            if (tex != null) { if (Widgets.ButtonImage(rect, tex, Color.white, GenUI.MouseoverColor)) onClick(); }
            else             { if (GUI.Button(rect, texName)) onClick(); }
            TooltipHandler.TipRegion(rect, tipKey.Translate());
        }

        private void DrawToggleButton(float x, float y, float size, string texName, bool active,
            string activeTip, string inactiveTip, Color activeColor, Action onClick)
        {
            var tex  = ContentFinder<Texture2D>.Get("UI/SKIPA/" + texName, false);
            var rect = new Rect(x, y, size, size);
            Color col = active ? activeColor : new Color(0.45f, 0.45f, 0.45f);
            if (tex != null) { if (Widgets.ButtonImage(rect, tex, col, Color.white)) onClick(); }
            else
            {
                GUI.color = col;
                if (GUI.Button(rect, texName.ToUpper())) onClick();
                GUI.color = Color.white;
            }
            TooltipHandler.TipRegion(rect, active ? activeTip : inactiveTip);
        }

        private void SpawnImmigrants()
        {
            var map = Find.CurrentMap;
            if (map == null) return;
            int count = SKIPAMod.Settings.immigrantCount;
            if (count <= 0) count = 1;
            if (count > 500)
            {
                Find.WindowStack.Add(new Dialog_MessageBox(
                    "SKIPA_LargeImmigrantWarning".Translate(count),
                    "SKIPA_Confirm".Translate(), () => DoSpawnImmigrants(map, count),
                    "SKIPA_Cancel".Translate(), null));
                return;
            }
            DoSpawnImmigrants(map, count);
        }

        private void DoSpawnImmigrants(Map map, int count)
        {
            IntVec3 spawnSpot = CellFinder.RandomEdgeCell(map);
            for (int i = 0; i < count; i++)
            {
                XenotypeDef xenotype = PickXenotype(map);
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    kind: PawnKindDefOf.Colonist, faction: Faction.OfPlayer,
                    forceGenerateNewPawn: true, forcedXenotype: xenotype));
                IntVec3 cell = CellFinder.RandomClosewalkCellNear(spawnSpot, map, 8);
                GenSpawn.Spawn(pawn, cell, map);
            }
            Find.LetterStack.ReceiveLetter(
                "SKIPA_ImmigrantLetterLabel".Translate(count),
                "SKIPA_ImmigrantLetterText".Translate(count),
                LetterDefOf.PositiveEvent,
                new LookTargets(spawnSpot, map));
            Messages.Message("SKIPA_ImmigrantsArrived".Translate(count), MessageTypeDefOf.PositiveEvent);
        }

        private XenotypeDef PickXenotype(Map map)
        {
            var s = SKIPAMod.Settings;
            if (s.xenotypeMode == "random")
                return DefDatabase<XenotypeDef>.AllDefsListForReading.RandomElement();
            if (s.xenotypeMode == "custom" && s.customXenotypes.Count > 0)
            {
                var def = DefDatabase<XenotypeDef>.GetNamedSilentFail(s.customXenotypes.RandomElement());
                if (def != null) return def;
            }
            var colonists = map.mapPawns.FreeColonists;
            if (colonists.Any())
            {
                var top = colonists
                    .Where(p => p.genes?.Xenotype != null)
                    .GroupBy(p => p.genes.Xenotype)
                    .OrderByDescending(g => g.Count())
                    .FirstOrDefault();
                if (top != null) return top.Key;
            }
            return XenotypeDefOf.Baseliner;
        }
    }
}
