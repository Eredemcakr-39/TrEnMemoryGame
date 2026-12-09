using UnityEngine;

public sealed class ChestStoreItem : MonoBehaviour
{
    [SerializeField] private string chestId;
    [SerializeField] private Sprite openedArtwork;

    internal string ChestId => chestId;
    internal Sprite OpenedArtwork => openedArtwork;
}