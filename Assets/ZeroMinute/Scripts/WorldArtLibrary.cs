using UnityEngine;

namespace ZeroMinute
{
    public sealed class WorldArtLibrary : MonoBehaviour
    {
        [Header("Textured surfaces")]
        public Material cobblestoneMaterial;
        public Material roadMaterial;
        public Material roofMaterial;
        public Material terminalBodyMaterial;
        public Material terminalScreenMaterial;
        public Material presentBarrierMaterial;
        public Material echoBarrierMaterial;
        public Material districtGateMaterial;
        public Material towerGateMaterial;
        public Material checkpointMaterial;
        public Material enemyBodyMaterial;
        public Material playerBodyMaterial;
        public Material medkitMaterial;
        public Material clockMarkerMaterial;
        public Material[] highRiseMaterials;
        public Material[] hubMaterials;
        public Material[] marketMaterials;
        public Material[] archiveMaterials;
        public Material[] foundryMaterials;
        public Material[] towerMaterials;

        [Header("Modular architecture")]
        public GameObject[] hubProps;
        public GameObject[] marketProps;
        public GameObject[] archiveProps;
        public GameObject[] foundryProps;
        public GameObject[] towerProps;

        [Header("Collectibles")]
        public GameObject[] shardPrefabs;

        public Material GetSurfaceMaterial(Transform parent, string objectName)
        {
            string lowered = objectName != null ? objectName.ToLowerInvariant() : string.Empty;

            if (lowered.Contains("дом-эхо"))
            {
                return Pick(highRiseMaterials, objectName);
            }

            if (lowered.Contains("навес"))
            {
                return roofMaterial;
            }

            if (lowered.Contains("основание") ||
                lowered.Contains("площадь") ||
                lowered.Contains("платформа") ||
                lowered.Contains("цех"))
            {
                return cobblestoneMaterial;
            }

            if (lowered.Contains("проспект") ||
                lowered.Contains("магистраль") ||
                lowered.Contains("путь"))
            {
                return roadMaterial != null ? roadMaterial : cobblestoneMaterial;
            }

            Material[] source = ResolveMaterialSet(parent);
            return Pick(source, objectName);
        }

        public GameObject GetShardPrefab(int index)
        {
            if (shardPrefabs == null || shardPrefabs.Length == 0) return null;
            return shardPrefabs[Mathf.Abs(index) % shardPrefabs.Length];
        }

        private Material[] ResolveMaterialSet(Transform parent)
        {
            string group = parent != null ? parent.name : string.Empty;
            if (group.StartsWith("01")) return marketMaterials;
            if (group.StartsWith("02")) return archiveMaterials;
            if (group.StartsWith("03")) return foundryMaterials;
            if (group.StartsWith("04")) return towerMaterials;
            return hubMaterials;
        }

        private static Material Pick(Material[] source, string key)
        {
            if (source == null || source.Length == 0) return null;
            int hash = key == null ? 0 : key.GetHashCode();
            int index = Mathf.Abs(hash == int.MinValue ? 0 : hash) % source.Length;
            return source[index];
        }
    }
}
