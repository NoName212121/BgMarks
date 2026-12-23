using UnityEngine;

public class TeammatePingSpell : Spell
{
	protected override void OnBirth(SpellStateType prevStateType)
	{
		if (GameMgr.Get() != null && GameMgr.Get().Is2v2Game())
		{
			Transform child = transform.GetChild(0);
			if (child != null)
			{
				child.localPosition = new Vector3(Mathf.Abs(child.localPosition.x) * -1f, child.localPosition.y, child.localPosition.z);
				Transform child2 = child.GetChild(0);
				SpriteRenderer spriteRenderer = (((object)child2 != null) ? child2.GetComponent<SpriteRenderer>() : null);
				if (spriteRenderer != null)
				{
					spriteRenderer.flipX = true;
				}
			}
		}
		base.OnBirth(prevStateType);
	}

	protected override void OnDestroy()
	{
		NotifyPortalOfPingRemoval();
		base.OnDestroy();
	}

	public override void Hide()
	{
		NotifyPortalOfPingRemoval();
		base.Hide();
	}

	private void NotifyPortalOfPingRemoval()
	{
		Actor componentInParent = GetComponentInParent<Actor>();
		if (TeammateBoardViewer.Get() != null)
		{
			TeammateBoardViewer.Get().RemovePortalPingIfInteriorIsActor(componentInParent);
		}
	}
}
