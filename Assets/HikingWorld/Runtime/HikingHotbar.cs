using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HikingWorld
{
    /// <summary>
    /// Nine quick-access references to real scene objects.  A slot never duplicates an item:
    /// collect hides the original, selecting equips that original, and dropping restores it to the world.
    /// Overflow is handed to a worn HikingBackpack only.
    /// </summary>
    [RequireComponent(typeof(MountainPlayer), typeof(HikingInput))]
    public sealed class HikingHotbar : MonoBehaviour
    {
        public const int SlotCount = 9;
        readonly HikingInteractable[] slots = new HikingInteractable[SlotCount];
        MountainPlayer player;
        HikingInput input;
        int selected = -1;
        static readonly Key[] SlotKeys={Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4,Key.Digit5,Key.Digit6,Key.Digit7,Key.Digit8,Key.Digit9};

        public int SelectedIndex => selected;
        public HikingInteractable SelectedItem => selected >= 0 ? slots[selected] : null;
        public HikingInteractable Senter => FindSenter();
        public bool HasSenter => Senter != null;
        public int Count { get { PurgeMissing(); int count = 0; foreach (var item in slots) if (item != null) count++; return count; } }
        public bool IsFull => Count >= SlotCount;
        public HikingInteractable Get(int index) => index >= 0 && index < SlotCount ? slots[index] : null;

        void Awake()
        {
            player = GetComponent<MountainPlayer>();
            input = GetComponent<HikingInput>();
        }

        /// <summary>Collects a physical item into the next free quick slot, or a worn backpack on overflow.</summary>
        public bool Collect(HikingInteractable item)
        {
            if (input.blockGameplay || Time.timeScale <= 0 || item == null || item.GetComponent<HikingBackpack>() != null)
                return false;
            if (Contains(item))
                return true;
            int free = FirstFreeSlot();
            if (free >= 0)
            {
                Put(free, item);
                HikingDiscovery.Notify(item.description + " masuk slot " + (free + 1));
                return true;
            }
            var backpack = FindWornBackpack();
            if (backpack != null && backpack.StoreFromHotbar(item))
            {
                HikingDiscovery.Notify("Hotbar penuh · " + item.description + " masuk ransel");
                return true;
            }
            HikingDiscovery.Notify(backpack == null
                                       ? "Hotbar 1–9 penuh · pakai ransel untuk membawa lebih banyak"
                                       : "Hotbar dan ransel penuh · kosongkan satu slot");
            return false;
        }

        /// <summary>Moves an item recovered from the backpack to a free quick slot.</summary>
        public bool AddFromBackpack(HikingInteractable item)
        {
            int free = FirstFreeSlot();
            if (item == null || free < 0)
                return false;
            Put(free, item);
            return true;
        }

        /// <summary>Registers an XR-held object as a quick slot without hiding it from the active controller.</summary>
        public bool RegisterXRGrab(HikingInteractable item)
        {
            if (item == null || item.GetComponent<HikingBackpack>() != null || Contains(item))
                return Contains(item);
            int free = FirstFreeSlot();
            if (free < 0)
            {
                HikingDiscovery.Notify("Hotbar penuh · lepaskan atau simpan barang sebelum mengambil lagi");
                return false;
            }
            slots[free] = item;
            selected = free;
            return true;
        }

        public void Select(int index)
        {
            if (index < 0 || index >= SlotCount || input.blockGameplay || player.XRActive)
                return;
            if(slots[index]==null || (selected==index && player.HeldItem==slots[index]))
            {
                player.EmptyHands(); selected=index; return;
            }
            if (selected == index && player.HeldItem == slots[index])
                return;
            selected = index;
            player.EquipFromHotbar(slots[index]);
        }

        public void ToggleSenterLight()
        {
            var torch = FindSenter();
            if (torch == null || input.blockGameplay || Time.timeScale <= 0)
                return;
            int index = IndexOf(torch);
            if (index >= 0 && player.HeldItem != torch)
                Select(index);
            torch.Activate();
        }

        /// <summary>Called by MountainPlayer's E drop. It removes the held item from quick access first.</summary>
        public bool ReleaseForDrop(HikingInteractable item)
        {
            int index = IndexOf(item);
            if (index < 0)
                return false;
            slots[index] = null;
            if (selected == index)
                selected = -1;
            return true;
        }

        public bool Contains(HikingInteractable item) => IndexOf(item) >= 0;
        public int IndexOf(HikingInteractable item)
        {
            for (int i = 0; i < SlotCount; i++) if (slots[i] == item) return i;
            return -1;
        }

        void Put(int index, HikingInteractable item)
        {
            slots[index] = item;
            item.gameObject.SetActive(false);
        }

        int FirstFreeSlot()
        {
            PurgeMissing();
            for (int i = 0; i < SlotCount; i++) if (slots[i] == null) return i;
            return -1;
        }

        HikingInteractable FindSenter()
        {
            for (int i = 0; i < SlotCount; i++)
                if (slots[i] != null && (slots[i].description.ToLowerInvariant().Contains("senter") || slots[i].hotbarItem))
                    return slots[i];
            return null;
        }

        HikingBackpack FindWornBackpack()
        {
            var pack = FindAnyObjectByType<HikingBackpack>();
            return pack != null && pack.IsWorn ? pack : null;
        }

        void PurgeMissing()
        {
            for (int i = 0; i < SlotCount; i++)
                if (slots[i] == null) slots[i] = null;
        }

        void Update()
        {
            if (input.blockGameplay || Time.timeScale <= 0 || player.InventoryOpen)
                return;
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (HikingBindings.Down(11))
                ToggleSenterLight();
            for (int i = 0; i < SlotKeys.Length; i++)
                if (keyboard[SlotKeys[i]].wasPressedThisFrame)
                    Select(i);
        }
    }
}
