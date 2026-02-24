using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Watermelon;

namespace Watermelon.JellyMerge
{
    /// <summary>
    /// Controlls colors of all materials used at game. Use static SetRandomPreset or inst SetPreset() to change color theme.
    /// </summary>
    public class ColorsController : MonoBehaviour
    {
        private static ColorsController instance;

        [Header("References")]
        public List<ColorsPreset> presetsList;
        public List<Material> materials;

        public Material color1Material;
        public Material color2Material;
        public Material color3Material;
        public Material bordersMaterial;
        public Material backplaneMaterial;

        public static ColorsPreset CurrentPreset
        {
            get { return instance.presetsList[instance.currentPresetIndex >= 0 ? instance.currentPresetIndex : 0]; }
        }

        private int currentPresetIndex = 0;

#if UNITY_EDITOR
        [HideInInspector]
        public ColorsPreset currentPresetEditor;
#endif

        public delegate void ColorsEvent();
        public static ColorsEvent OnColorsPresetChanged;

        private void Awake()
        {
            instance = this;
            materials = Enumerable.Range(0, (int)CellType.Color10 - (int)CellType.Color1).Select(i =>
            {
                var mat = Instantiate(color1Material);
                mat.color = presetsList[0].colors[i];
                return mat;
            }).ToList();

            presetsList.Shuffle();
        }

        public static void SetRandomPreset()
        {
            instance.SetPreset(instance.presetsList[instance.currentPresetIndex]);
        }

        public void SetPreset(ColorsPreset colorsPreset)
        {
            instance.currentPresetIndex++;

            if (instance.currentPresetIndex >= instance.presetsList.Count)
            {
                instance.currentPresetIndex = 0;
            }

            color1Material.color = colorsPreset.color1;
            color2Material.color = colorsPreset.color2;
            color3Material.color = colorsPreset.color3;
            bordersMaterial.color = colorsPreset.borders;
            backplaneMaterial.color = colorsPreset.backplane;


            OnColorsPresetChanged?.Invoke();

#if UNITY_EDITOR
            currentPresetEditor = colorsPreset;
#endif
        }

        public static Material GetColorMaterial(CellType cellType)
        {
            return instance.materials[(int)cellType - (int)CellType.Color1];
        }

#if UNITY_EDITOR
        public static void EditorSetRandomPresetInverse()
        {
            instance.currentPresetIndex--;

            if (instance.currentPresetIndex < 0)
            {
                instance.currentPresetIndex = instance.presetsList.Count - 1;
            }

            instance.SetPreset(instance.presetsList[instance.currentPresetIndex]);
        }
#endif

    }
}