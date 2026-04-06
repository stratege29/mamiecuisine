using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Social;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays a notification badge on the map HUD when the player
    /// has pending life gifts from friends. Pulses to draw attention.
    /// Attach to a UI element near the lives display or friends button.
    /// </summary>
    public class LifeBadgeUI : MonoBehaviour
    {
        [SerializeField] private GameObject _badgeRoot;
        [SerializeField] private TextMeshProUGUI _countText;
        [SerializeField] private Image _badgeIcon;
        [SerializeField] private float _pulseScale = 1.2f;
        [SerializeField] private float _pulseDuration = 0.5f;

        private int _lastCount;
        private Tweener _pulseTween;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.LivesReceivedEvent>(OnLivesReceived);
            GameEvents.Subscribe<GameEvents.PendingLivesCountChangedEvent>(OnPendingCountChanged);
            Refresh();
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.LivesReceivedEvent>(OnLivesReceived);
            GameEvents.Unsubscribe<GameEvents.PendingLivesCountChangedEvent>(OnPendingCountChanged);
            _pulseTween?.Kill();
        }

        /// <summary>
        /// Refresh badge from current LifeGiftManager state.
        /// </summary>
        public void Refresh()
        {
            int count = LifeGiftManager.PendingCount;
            UpdateBadge(count);
        }

        private void UpdateBadge(int count)
        {
            bool show = count > 0;
            _badgeRoot.SetActive(show);

            if (show)
            {
                _countText.text = count > 99 ? "99+" : count.ToString();

                // Pulse animation when count increases
                if (count > _lastCount)
                {
                    _pulseTween?.Kill();
                    _badgeRoot.transform.localScale = Vector3.one;
                    _pulseTween = _badgeRoot.transform
                        .DOPunchScale(Vector3.one * (_pulseScale - 1f), _pulseDuration, 1, 0.5f)
                        .SetEase(Ease.OutBack);
                }
            }

            _lastCount = count;
        }

        private void OnLivesReceived(GameEvents.LivesReceivedEvent evt)
        {
            UpdateBadge(evt.Count);
        }

        private void OnPendingCountChanged(GameEvents.PendingLivesCountChangedEvent evt)
        {
            UpdateBadge(evt.Count);
        }
    }
}
