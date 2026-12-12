using UnityEngine;

public class CarModelRandomizer : MonoBehaviour
{
    [Tooltip("Preview model already inside the prefab. Replaced at runtime when Model Prefabs has entries.")]
    [SerializeField] Transform defaultModel;

    [Tooltip("Candidate car model prefabs/FBXs to randomly choose from on spawn.")]
    [SerializeField] GameObject[] modelPrefabs;

    void Awake()
    {
        GameObject chosen = PickRandomModel();
        if (chosen == null)
            return;

        Transform parent = defaultModel != null ? defaultModel.parent : transform;
        Vector3 localPos = defaultModel != null ? defaultModel.localPosition : Vector3.zero;
        Quaternion localRot = defaultModel != null ? defaultModel.localRotation : Quaternion.identity;
        Vector3 localScale = defaultModel != null ? defaultModel.localScale : Vector3.one;

        if (defaultModel != null)
            Destroy(defaultModel.gameObject);

        GameObject instance = Instantiate(chosen, parent, false);
        instance.name = "Model";
        instance.transform.SetLocalPositionAndRotation(localPos, localRot);
        instance.transform.localScale = localScale;
        SetLayerRecursive(instance, gameObject.layer);
    }

    GameObject PickRandomModel()
    {
        if (modelPrefabs == null || modelPrefabs.Length == 0)
            return null;

        int validCount = 0;
        for (int i = 0; i < modelPrefabs.Length; i++)
        {
            if (modelPrefabs[i] != null)
                validCount++;
        }

        if (validCount == 0)
            return null;

        int target = Random.Range(0, validCount);
        for (int i = 0; i < modelPrefabs.Length; i++)
        {
            if (modelPrefabs[i] == null) continue;
            if (target-- == 0)
                return modelPrefabs[i];
        }

        return null;
    }

    static void SetLayerRecursive(GameObject obj, int layer)
    {
        obj.layer = layer;
        Transform t = obj.transform;
        for (int i = 0; i < t.childCount; i++)
            SetLayerRecursive(t.GetChild(i).gameObject, layer);
    }
}
