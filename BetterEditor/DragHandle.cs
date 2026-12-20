using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BetterEditor;

public sealed class DragHandle : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IPointerClickHandler
{
	private RectTransform _rect;

	private Action _afterDrag;

	private Action _onClick;

	private bool _dragged;

	public void Initialize(RectTransform rect, Action afterDrag, Action onClick)
	{
		_rect = rect;
		_afterDrag = afterDrag;
		_onClick = onClick;
	}

	public void OnBeginDrag(PointerEventData eventData)
	{
		_dragged = false;
	}

	public void OnDrag(PointerEventData eventData)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		Vector2 delta = eventData.delta;
		if (delta.sqrMagnitude > 0.5f)
		{
			_dragged = true;
		}
		RectTransform rect = _rect;
		rect.anchoredPosition += eventData.delta / Mathf.Max(0.1f, ((Transform)_rect).lossyScale.x);
		_afterDrag?.Invoke();
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		if (!_dragged)
		{
			_onClick?.Invoke();
		}
		_dragged = false;
	}
}
