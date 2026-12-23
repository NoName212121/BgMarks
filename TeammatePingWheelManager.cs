using System.Collections.Generic;
using UnityEngine;

public class TeammatePingWheelManager : MonoBehaviour
{
	private Actor m_viewingActor;

	private Spell m_pingWheel;

	private bool m_disablePingWheels;

	private List<Actor> m_actorsWithPing = new List<Actor>();

	private static TeammatePingWheelManager s_instance;

	public void Awake()
	{
		s_instance = this;
	}

	private void OnDestroy()
	{
		s_instance = null;
	}

	public static TeammatePingWheelManager Get()
	{
		return s_instance;
	}

	public void AddActorHasPing(Actor actor)
	{
		m_actorsWithPing.Add(actor);
	}

	public void RemoveActorHasPing(Actor actor)
	{
		m_actorsWithPing.Remove(actor);
	}

	public void ClearAllPings()
	{
		foreach (Actor item in new List<Actor>(m_actorsWithPing))
		{
			if (item != null)
			{
				item.RemovePing();
			}
		}
		m_actorsWithPing.Clear();
		HideAllPingWheels();
	}

	public void HidePingOptions(Actor actor)
	{
		if (!(m_pingWheel == null) && !(actor == null))
		{
			if ((bool)actor.GetCard())
			{
				actor.GetCard().FocusCardWhilePingwheelIsActive(false);
			}
			TB_BaconShop obj = GameState.Get().GetGameEntity() as TB_BaconShop;
			if (obj != null)
			{
				obj.NotifyPingWheelClosed();
			}
			actor.ActivateSpellDeathState(SpellType.TEAMMATE_PING_WHEEL);
			m_pingWheel = null;
			m_viewingActor = null;
		}
	}

	private void ShowPingOptions(Actor actor)
	{
		if (m_disablePingWheels || m_pingWheel != null)
		{
			return;
		}
		Spell spell = actor.ActivateSpellBirthState(SpellType.TEAMMATE_PING_WHEEL);
		if (spell == null)
		{
			return;
		}
		if ((bool)actor.GetCard())
		{
			actor.GetCard().FocusCardWhilePingwheelIsActive(true);
		}
		m_pingWheel = spell;
		m_viewingActor = actor;
		if (actor.GetActivePingType() != TEAMMATE_PING_TYPE.INVALID)
		{
			actor.RemovePingAndNotifyTeammate();
		}
		for (int i = 0; i < m_pingWheel.transform.childCount; i++)
		{
			TeammatePingOptions component = m_pingWheel.transform.GetChild(i).gameObject.GetComponent<TeammatePingOptions>();
			if (component != null)
			{
				component.ShowPingOption(actor);
			}
		}
		Transform child = m_pingWheel.transform.GetChild(1);
		if (child != null)
		{
			TB_BaconShop obj = GameState.Get().GetGameEntity() as TB_BaconShop;
			if (obj != null)
			{
				obj.NotifyPingWheelActive(child.gameObject);
			}
		}
	}

	public void ShowPingWheel(Actor actor)
	{
		if (!actor.ArePingsBlocked())
		{
			if (m_viewingActor != actor)
			{
				HidePingOptions(m_viewingActor);
			}
			ShowPingOptions(actor);
		}
	}

	public void HideAllPingWheels()
	{
		HidePingOptions(m_viewingActor);
	}

	public void SetPingWheelDisabled(bool disabled)
	{
		m_disablePingWheels = disabled;
	}

	public Actor GetActorWithActivePingWheel()
	{
		return m_viewingActor;
	}
}
