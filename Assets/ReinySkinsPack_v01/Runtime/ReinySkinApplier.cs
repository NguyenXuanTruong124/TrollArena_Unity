using System;
using UnityEngine;

namespace TrollArena.Cosmetics.ReinyV1
{
    // Visual application only. Shop/backend must authorize ownership before calling Apply.
    [DisallowMultipleComponent]
    public sealed class ReinySkinApplier : MonoBehaviour
    {
        [Serializable]
        public struct MaterialSlot
        {
            public Renderer renderer;
            public int index;
            public MaterialSlot(Renderer target, int materialIndex) { renderer = target; index = materialIndex; }
        }
        [SerializeField] private ReinySkinDefinition initialSkin;
        [SerializeField] private MaterialSlot[] slots = Array.Empty<MaterialSlot>();
        public ReinySkinDefinition CurrentSkin { get; private set; }
        public int SlotCount => slots.Length;

        private void OnEnable() { if (initialSkin != null) Apply(initialSkin); }

        public bool Apply(ReinySkinDefinition skin)
        {
            if (skin == null || skin.Material == null || slots.Length == 0) return false;
            // Validate first so invalid configuration cannot partially update a character.
            foreach (var slot in slots)
                if (slot.renderer == null || slot.index < 0 || slot.index >= slot.renderer.sharedMaterials.Length) return false;
            foreach (var slot in slots)
            {
                var materials = slot.renderer.sharedMaterials;
                materials[slot.index] = skin.Material;
                slot.renderer.sharedMaterials = materials;
            }
            CurrentSkin = skin;
            return true;
        }
#if UNITY_EDITOR
        public void Configure(ReinySkinDefinition skin, MaterialSlot[] targets) { initialSkin = skin; slots = targets; }
#endif
    }
}
