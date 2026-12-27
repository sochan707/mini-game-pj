using System;
using UnityEngine;
using UnityEngine.UI;

public enum PodiumRank
{
    First = 1,
    Second = 2,
    Third = 3,
    Fourth = 4
}

public class PodiumController : MonoBehaviour
{
    [Serializable]
    private struct Slot
    {
        public RectTransform pillar;
        public Image badge;
    }

    [Serializable]
    private struct RankStyle
    {
        [Min(1)] public float height;
        public Sprite badge;
    }

    [SerializeField] private Slot[] slots = new Slot[4];
    [SerializeField] private RankStyle first;
    [SerializeField] private RankStyle second;
    [SerializeField] private RankStyle third;
    [SerializeField] private RankStyle fourth;

    // Each player keeps a separate column, even when several use the same style.
    public void SetRank(int column, PodiumRank rank)
    {
        RankStyle style = rank switch
        {
            PodiumRank.First => first,
            PodiumRank.Second => second,
            PodiumRank.Third => third,
            PodiumRank.Fourth => fourth,
            _ => throw new ArgumentOutOfRangeException(nameof(rank))
        };

        Slot slot = slots[column];
        slot.pillar.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, style.height);
        slot.badge.sprite = style.badge;
    }
}
