#pragma warning disable 0649, 0169
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Flipora.UI.Gameplay
{
    /// <summary>
    /// Controls card distribution (dealing), drawing, and play animations in the gameplay arena.
    /// Provides smooth flying trajectories, arc curves, and scale punches.
    /// </summary>
    public class CardAnimationManager : MonoBehaviour
    {
        [SerializeField] private Sprite _cardBackSprite;
        private Transform _canvasTransform;
        private readonly List<GameObject> _activeGhosts = new List<GameObject>();

        public void Initialize(Transform canvasTransform, Sprite cardBackSprite = null)
        {
            _canvasTransform = canvasTransform;
            if (cardBackSprite != null)
            {
                _cardBackSprite = cardBackSprite;
            }
        }

        public void CancelAllAnimations()
        {
            StopAllCoroutines();
            for (int i = _activeGhosts.Count - 1; i >= 0; i--)
            {
                if (_activeGhosts[i] != null)
                {
                    Destroy(_activeGhosts[i]);
                }
            }
            _activeGhosts.Clear();
        }

        public void PlayDealAnimation(Vector3 fromDeckPos, Vector3[] targetSeatPositions, Action onComplete = null)
        {
            PlayDealAnimation(fromDeckPos, targetSeatPositions, null, onComplete, 7);
        }

        public void PlayDealAnimation(Vector3 fromDeckPos, Vector3[] targetSeatPositions, Action<int, int> onCardArrived, Action onComplete = null, int cardsPerSeat = 7)
        {
            StartCoroutine(DealCardsRoutine(fromDeckPos, targetSeatPositions, onCardArrived, onComplete, cardsPerSeat));
        }

        public void PlayDrawAnimation(Vector3 fromDeckPos, Vector3 targetPos, Action onComplete = null)
        {
            StartCoroutine(FlyCardRoutine(fromDeckPos, targetPos, 0.28f, Vector3.one * 0.95f, onComplete));
        }

        public void PlayCardAnimation(Vector3 fromHandPos, Vector3 toDiscardPos, Action onComplete = null)
        {
            StartCoroutine(FlyCardRoutine(fromHandPos, toDiscardPos, 0.22f, Vector3.one * 1.05f, onComplete));
        }

        private IEnumerator DealCardsRoutine(Vector3 deckPos, Vector3[] seatPositions, Action<int, int> onCardArrived, Action onComplete, int cardsPerSeat)
        {
            if (seatPositions == null || seatPositions.Length == 0 || cardsPerSeat <= 0)
            {
                onComplete?.Invoke();
                yield break;
            }

            int remaining = cardsPerSeat * seatPositions.Length;
            float dealDelay = seatPositions.Length > 6 ? 0.014f : 0.035f;
            for (int r = 0; r < cardsPerSeat; r++)
            {
                for (int s = 0; s < seatPositions.Length; s++)
                {
                    int seatIdx = s;
                    int cardIdx = r;
                    StartCoroutine(FlyCardRoutine(deckPos, seatPositions[seatIdx], 0.22f, Vector3.one * 0.75f, () =>
                    {
                        onCardArrived?.Invoke(seatIdx, cardIdx);
                        remaining--;
                    }));
                    yield return new WaitForSeconds(dealDelay);
                }
            }

            while (remaining > 0)
            {
                yield return null;
            }

            onComplete?.Invoke();
        }

        private IEnumerator FlyCardRoutine(Vector3 startWorldPos, Vector3 endWorldPos, float duration, Vector3 endScale, Action onComplete)
        {
            if (_canvasTransform == null) _canvasTransform = transform;

            GameObject ghost = new GameObject("Anim_FlyingCard", typeof(RectTransform), typeof(Image));
            _activeGhosts.Add(ghost);
            ghost.transform.SetParent(_canvasTransform, false);
            ghost.transform.position = startWorldPos;

            RectTransform rt = ghost.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(140f, 196f);

            Image img = ghost.GetComponent<Image>();
            if (_cardBackSprite == null)
            {
                _cardBackSprite = FliporaUITheme.GetCardBackSprite();
            }

            if (_cardBackSprite != null)
            {
                img.sprite = _cardBackSprite;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(0.06f, 0.19f, 0.33f); // Deep navy
            }
            img.raycastTarget = false;

            float elapsed = 0f;
            Vector3 startScale = Vector3.one * 0.6f;
            float startAngle = UnityEngine.Random.Range(-15f, 15f);
            float endAngle = UnityEngine.Random.Range(-6f, 6f);

            while (elapsed < duration)
            {
                if (ghost == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Ease out cubic
                float ease = 1f - Mathf.Pow(1f - t, 3);

                // Parabolic trajectory arc
                Vector3 currentPos = Vector3.Lerp(startWorldPos, endWorldPos, ease);
                float arcHeight = Mathf.Sin(t * Mathf.PI) * 45f;
                currentPos.y += arcHeight;

                ghost.transform.position = currentPos;
                ghost.transform.localScale = Vector3.Lerp(startScale, endScale, ease);
                ghost.transform.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(startAngle, endAngle, ease));

                yield return null;
            }

            _activeGhosts.Remove(ghost);
            if (ghost != null)
            {
                Destroy(ghost);
            }
            onComplete?.Invoke();
        }
    }
}
