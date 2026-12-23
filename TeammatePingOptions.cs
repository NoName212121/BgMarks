using System;
using System.Collections.Generic;
using PegasusGame;
using UnityEngine;

public class TeammatePingOptions : MonoBehaviour
{
	[Serializable]
	public class PingOption
	{
		public TEAMMATE_PING_TYPE type;

		[Tooltip("Show option when on friendly side")]
		public bool friendlySide;

		[Tooltip("Show option when on opposing side")]
		public bool opposingSide;

		[Tooltip("Show option when card is in your teammates gamestate")]
		public bool teammatesCards;

		[Tooltip("Show option when card is in your gamestate")]
		public bool myCards;

		[Tooltip("Only show during mulligan/hero slecet")]
		public bool onlyMulligan;
	}

	public List<PingOption> m_pingOptions = new List<PingOption>();

	private bool m_viewing;

	private PingOption m_currrentOption;

	private Actor m_actor;

	private bool m_isTeammatesCard;

	private PlayMakerFSM m_fsm;

	private bool m_mousedOver;

	private const string EXCLAMATION_SPRITE = "TeammatePing_Exclamation.png:63f21db6e902a6f45a23f66d9cb024d6";

	private const string CHECK_SPRITE = "TeammatePing_Check.png:7abbfd09067553343ad25ddd3d954830";

	private const string CROSS_SPRITE = "TeammatePing_X.png:85f9a6fc96185be4f9277afa1d296476";

	private const string WARP_SPRITE = "TeammatePing_Warp.png:11b6bd4333f59034dade71f6e85d1a38";

	private const string QUESTION_SPRITE = "TeammatePing_Question.png:b83549f046fc1fe4a8538653d3e365fe";

	private void Awake()
	{
		m_fsm = GetComponent<PlayMakerFSM>();
	}

	private void Update()
	{
		if (gameObject.layer != 8)
		{
			LayerUtils.SetLayer(gameObject, GameLayer.CardRaycast);
		}
	}

	private static string GetSpriteForPingType(TEAMMATE_PING_TYPE pingType)
	{
		switch (pingType)
		{
		case TEAMMATE_PING_TYPE.EXCLAMATION:
			return "TeammatePing_Exclamation.png:63f21db6e902a6f45a23f66d9cb024d6";
		case TEAMMATE_PING_TYPE.CHECK:
			return "TeammatePing_Check.png:7abbfd09067553343ad25ddd3d954830";
		case TEAMMATE_PING_TYPE.CROSS:
			return "TeammatePing_X.png:85f9a6fc96185be4f9277afa1d296476";
		case TEAMMATE_PING_TYPE.WARP:
			return "TeammatePing_Warp.png:11b6bd4333f59034dade71f6e85d1a38";
		case TEAMMATE_PING_TYPE.QUESTION:
			return "TeammatePing_Question.png:b83549f046fc1fe4a8538653d3e365fe";
		default:
			return "";
		}
	}

	public static void SetSpriteFromPingType(SpriteRenderer spriteRenderer, TEAMMATE_PING_TYPE pingType)
	{
		string spriteForPingType = GetSpriteForPingType(pingType);
		if (!string.IsNullOrEmpty(spriteForPingType))
		{
			Sprite sprite = AssetLoader.Get().LoadAsset<Sprite>(spriteForPingType);
			spriteRenderer.sprite = sprite;
		}
	}

	public void ShowPingOption(Actor actor)
	{
		bool flag = actor.GetEntity().IsControlledByFriendlySidePlayer();
		bool flag2 = false;
		if (HSDuosViewer.Get() != null)
		{
			flag2 = HSDuosViewer.Get().IsObservingTeammate();
		}
		if (TeammateBoardViewer.Get() != null)
		{
			flag2 = TeammateBoardViewer.Get().IsActorTeammates(actor);
		}
		bool flag3 = MulliganManager.Get() != null && MulliganManager.Get().IsMulliganActive();
		foreach (PingOption pingOption in m_pingOptions)
		{
			if ((!flag2 || !pingOption.teammatesCards) && (flag2 || !pingOption.myCards))
			{
				HidePingOption();
			}
			else if (pingOption.onlyMulligan && !flag3)
			{
				HidePingOption();
			}
			else if (actor.GetEntity().GetZone() == TAG_ZONE.PLAY && (actor.GetEntity().IsSpell() || actor.GetEntity().IsSecretLike()))
			{
				HidePingOption();
			}
			else if ((flag && pingOption.friendlySide) || (!flag && pingOption.opposingSide))
			{
				SetSpriteFromPingType(transform.Find("PingIcon").GetComponent<SpriteRenderer>(), pingOption.type);
				gameObject.SetActive(true);
				LayerUtils.SetLayer(gameObject, GameLayer.CardRaycast);
				m_currrentOption = pingOption;
				m_actor = actor;
				m_isTeammatesCard = flag2;
				break;
			}
		}
	}

	public void HidePingOption()
	{
		gameObject.SetActive(false);
	}

	public void OptionSelected()
	{
		if (!(m_actor == null) && m_currrentOption != null)
		{
			if (HSDuosViewer.Get() != null)
			{
				HSDuosViewer.Get().PingEntity(new EntityPinged
				{
					EntityID = m_actor.GetEntity().GetEntityId(),
					PingType = (int)m_currrentOption.type,
					TeammateOwned = m_isTeammatesCard
				}, false);
			}
			else
			{
				m_actor.PingSelected(m_currrentOption.type);
			}
			Network.Get().SendPingTeammateEntity(m_actor.GetEntity().GetEntityId(), (int)m_currrentOption.type, m_isTeammatesCard);
			m_fsm.SendEvent("Clicked");
		}
	}

	public void MousedOver()
	{
		if (!m_mousedOver)
		{
			m_fsm.SendEvent("HoverOn");
			m_mousedOver = true;
		}
	}

	public void MousedOut()
	{
		if (m_mousedOver)
		{
			m_fsm.SendEvent("HoverOff");
			m_mousedOver = false;
		}
	}
}
