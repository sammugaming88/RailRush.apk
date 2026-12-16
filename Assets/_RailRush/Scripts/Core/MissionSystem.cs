using System;
using System.Collections.Generic;
using UnityEngine;

namespace RailRush.Core
{
    public enum MissionEvent
    {
        Coins = 0,
        Distance = 1,
        PowerUps = 2,
        Trains = 3
    }

    public class MissionDefinition
    {
        public readonly string id;
        public readonly string title;
        public readonly MissionEvent type;
        public readonly int target;
        public readonly int reward;

        public MissionDefinition(string id, string title, MissionEvent type, int target, int reward)
        {
            this.id = id;
            this.title = title;
            this.type = type;
            this.target = target;
            this.reward = reward;
        }
    }

    public class MissionSlot
    {
        public MissionDefinition Definition;
        public int Progress;
        public bool Completed;

        public float Fraction
        {
            get { return Definition == null ? 0f : Mathf.Clamp01(Progress / (float)Definition.target); }
        }
    }

    /// <summary>
    /// Three concurrent missions that persist between runs. Progress is reported
    /// by GameManager as the player collects, runs, dodges and picks up. When a
    /// mission completes its coin reward is banked immediately and a new mission
    /// takes its slot after the run ends.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public partial class MissionSystem
    {
        public const int SlotCount = 3;

        static readonly MissionDefinition[] Catalog =
        {
            new MissionDefinition("coins_120", "Collect 120 coins", MissionEvent.Coins, 120, 150),
            new MissionDefinition("run_600", "Run 600 m in one go", MissionEvent.Distance, 600, 200),
            new MissionDefinition("power_3", "Use 3 power-ups", MissionEvent.PowerUps, 3, 120),
            new MissionDefinition("trains_8", "Dodge 8 trains", MissionEvent.Trains, 8, 250),
            new MissionDefinition("coins_300", "Collect 300 coins", MissionEvent.Coins, 300, 350),
            new MissionDefinition("run_1500", "Run 1500 m in one go", MissionEvent.Distance, 1500, 500),
            new MissionDefinition("power_6", "Use 6 power-ups", MissionEvent.PowerUps, 6, 260),
            new MissionDefinition("trains_20", "Dodge 20 trains", MissionEvent.Trains, 20, 600)
        };

        readonly List<MissionSlot> slots = new List<MissionSlot>();

        public event Action<MissionSlot> MissionCompleted;

        public List<MissionSlot> Slots { get { return slots; } }

        public void Initialize(SaveData save)
        {
            slots.Clear();

            if (save.missions != null)
            {
                for (int i = 0; i < save.missions.Length; i++)
                {
                    MissionSave stored = save.missions[i];
                    MissionDefinition definition = FindDefinition(stored != null ? stored.id : null);
                    if (definition == null) continue;

                    MissionSlot slot = new MissionSlot();
                    slot.Definition = definition;
                    slot.Progress = stored.progress;
                    slot.Completed = stored.completed;
                    slots.Add(slot);
                }
            }

            while (slots.Count < SlotCount) slots.Add(NewSlot());
            while (slots.Count > SlotCount) slots.RemoveAt(slots.Count - 1);
        }

        public void Report(MissionEvent type, int amount)
        {
            if (amount <= 0) return;

            for (int i = 0; i < slots.Count; i++)
            {
                MissionSlot slot = slots[i];
                if (slot.Completed || slot.Definition.type != type) continue;

                slot.Progress += amount;
                if (slot.Progress < slot.Definition.target) continue;

                slot.Progress = slot.Definition.target;
                slot.Completed = true;
                if (MissionCompleted != null) MissionCompleted(slot);
            }
        }

        /// <summary>Replaces finished missions with the next ones in the catalog.</summary>
        public void RefreshCompleted()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].Completed) slots[i] = NewSlot();
            }
        }

        public void SaveInto(SaveData save)
        {
            MissionSave[] data = new MissionSave[slots.Count];
            for (int i = 0; i < slots.Count; i++)
            {
                data[i] = new MissionSave
                {
                    id = slots[i].Definition.id,
                    progress = slots[i].Progress,
                    completed = slots[i].Completed
                };
            }
            save.missions = data;
        }

        MissionSlot NewSlot()
        {
            MissionDefinition definition = PickUnused();
            MissionSlot slot = new MissionSlot();
            slot.Definition = definition;
            slot.Progress = 0;
            slot.Completed = false;
            return slot;
        }

        MissionDefinition PickUnused()
        {
            int start = UnityEngine.Random.Range(0, Catalog.Length);
            for (int attempt = 0; attempt < Catalog.Length; attempt++)
            {
                MissionDefinition candidate = Catalog[(start + attempt) % Catalog.Length];
                bool used = false;
                for (int i = 0; i < slots.Count; i++)
                {
                    if (slots[i].Definition != null && slots[i].Definition.id == candidate.id)
                    {
                        used = true;
                        break;
                    }
                }
                if (!used) return candidate;
            }
            return Catalog[start];
        }

        static MissionDefinition FindDefinition(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (Catalog[i].id == id) return Catalog[i];
            }
            return null;
        }
    }
}
