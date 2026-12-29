using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Invisible full-screen area behind the UI, so tapping a button never drops a block.</summary>
public class TapArea : MonoBehaviour, IPointerDownHandler
{
    public event Action Tapped;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (Tapped != null) Tapped();
    }
}
