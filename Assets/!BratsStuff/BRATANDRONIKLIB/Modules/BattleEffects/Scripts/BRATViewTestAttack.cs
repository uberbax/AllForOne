using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BRATANDRONIKLIB
{
    // One isolated presentation per test button. Gameplay continues on the original actors.
    public sealed class BRATViewTestAttack : MonoBehaviour
    {
        public UiLoopVideo actorPrefab;
        public BRATGraphicAttackSlash slashPrefab;
        [SerializeField] private GameObject worldSlashPrefab;
        [SerializeField, Min(.01f)] private float worldSlashScale = 1f;
        [SerializeField] private float worldSlashAngle;
        [SerializeField] private float alternateSlashAngle;
        public Transform battleActors;
        public SpriteRenderer slot;
        public Camera battleCamera;
        public bool temporaryEnemy;
        public int firstHitFrame;
        public int secondHitFrame = -1;
        public Vector2 firstHitUV;
        public Vector2 secondHitUV;
        public float effectHeight = .92f;

        private GameObject preview;
        private UiLoopVideo actor;
        private UiLoopVideo original;
        private CanvasGroup hiddenGroup;
        private bool ownsGroup;
        private float oldAlpha;
        private bool hidSlot;
        private bool oldForceOff;
        private Coroutine playing;
        private float height;
        private Vector3 footOffset;

        public void PlayPreview()
        {
            if (playing != null || !isActiveAndEnabled || !slot || !actorPrefab || (!worldSlashPrefab && !slashPrefab)) return;
            CreatePreview();
            playing = StartCoroutine(ShowAttack());
        }

        private void CreatePreview()
        {
            original = null;
            if (!temporaryEnemy && battleActors)
            {
                foreach (var candidate in battleActors.GetComponentsInChildren<UiLoopVideo>())
                    if (candidate.name == actorPrefab.name || candidate.name == actorPrefab.name + "(Clone)")
                    { original = candidate; break; }
            }
            preview = new GameObject("Test " + actorPrefab.name, typeof(RectTransform), typeof(Canvas));
            var canvas = preview.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            preview.transform.localScale = Vector3.one;
            canvas.worldCamera = battleCamera;
            var layer = original ? original.GetComponentInParent<Canvas>() : null;
            canvas.sortingLayerID = layer ? layer.sortingLayerID : slot.sortingLayerID;
            canvas.sortingOrder = (layer ? layer.sortingOrder : slot.sortingOrder) + 3;
            actor = Instantiate(actorPrefab, preview.transform, false);
            actor.name = "Preview Actor";
            var rect = (RectTransform)actor.transform;
            rect.anchoredPosition3D = Vector3.zero;
            var image = actor.GetComponent<RawImage>();
            image.raycastTarget = false;
            image.enabled = false;
            if (original)
            {
                var live = (RectTransform)original.transform;
                rect.sizeDelta = live.rect.size;
                rect.rotation = live.rotation;
                rect.localScale = new Vector3(Mathf.Sign(Vector3.Dot(live.TransformVector(Vector3.right),live.right))*Mathf.Abs(live.lossyScale.x),
                    Mathf.Abs(live.lossyScale.y),Mathf.Abs(live.lossyScale.z));
                height = rect.rect.height * Mathf.Abs(rect.localScale.y);
            }
            else
            {
                height = slot.sprite ? slot.sprite.bounds.size.y * Mathf.Abs(slot.transform.lossyScale.y) : 3.3f;
                float scale = height / Mathf.Max(1,rect.rect.height);
                rect.localScale = new Vector3(temporaryEnemy ? scale : -scale,scale,scale);
                var legs = rect.Find("legs");
                footOffset = legs ? legs.position - rect.position : Vector3.down*(height*.45f);
            }
            Follow();
        }

        private void Follow()
        {
            if (original) { preview.transform.position = original.transform.position; return; }
            Vector3 foot = slot.transform.position;
            if (temporaryEnemy && battleCamera)
            {
                float depth = battleCamera.WorldToViewportPoint(foot).z;
                foot.x = battleCamera.ViewportToWorldPoint(new Vector3(.73f,.5f,depth)).x;

            }
            preview.transform.position = foot-footOffset;
        }

        private IEnumerator ShowAttack()
        {
            actor.PlayFrameSyncedAttack();
            float deadline=Time.unscaledTime+actor.GetAnimationDuration("attack")+10f;
            bool first=false, second=false, shown=false;
            while (Time.unscaledTime < deadline)
            {
                Follow();
                if (actor.TryGetAnimationFrame("attack",out long frame))
                {
                    if (!shown) { HideOriginal(); shown=true; }
                    if (!first && frame>=firstHitFrame) { Strike(firstHitUV,false); first=true; }
                    if (!second && secondHitFrame>=0 && frame>=secondHitFrame) { Strike(secondHitUV,true); second=true; }
                }
                if (actor.IsAnimationFinished("attack")) break;
                yield return null;
            }
            if (!shown) Debug.LogWarning("Test attack video did not produce a frame: " + actorPrefab.name,this);
            if (temporaryEnemy && shown)
            {
                actor.Play("idle");
                yield return new WaitForSecondsRealtime(2f);
            }
            Release();
            playing=null;
        }

        private void HideOriginal()
        {
            if (original)
            {
                hiddenGroup=original.GetComponent<CanvasGroup>();
                ownsGroup=!hiddenGroup;
                if (ownsGroup) hiddenGroup=original.gameObject.AddComponent<CanvasGroup>();
                oldAlpha=hiddenGroup.alpha;
                hiddenGroup.alpha=0;
            }
            else if (!temporaryEnemy && slot.enabled && slot.gameObject.activeInHierarchy)
            {
                hidSlot=true;
                oldForceOff=slot.forceRenderingOff;
                slot.forceRenderingOff=true;
            }
        }

        private void Strike(Vector2 uv,bool alternate)
        {
            var framing=actor.GetComponent<UiVideoAspect>();
            if (!framing.TryGetWorldPoint(uv,out var position)) return;
            if (worldSlashPrefab)
            {
                var angle = alternate ? alternateSlashAngle : worldSlashAngle;
                var rotation = Quaternion.Euler(0f, 0f, angle);
                if (battleCamera) rotation = battleCamera.transform.rotation * rotation;
                var effect = Instantiate(worldSlashPrefab, position, rotation, preview.transform);
                effect.transform.localScale *= height * effectHeight * worldSlashScale;

                var canvas = preview.GetComponent<Canvas>();
                foreach (var renderer in effect.GetComponentsInChildren<ParticleSystemRenderer>())
                {
                    renderer.sortingLayerID = canvas.sortingLayerID;
                    renderer.sortingOrder += canvas.sortingOrder + 1;
                }
                foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>())
                {
                    var settings = particles.main;
                    settings.useUnscaledTime = true;
                }
                return;
            }

            var slash=Instantiate(slashPrefab,preview.transform,false);
            slash.rectTransform.sizeDelta=Vector2.one*height*effectHeight;
            slash.transform.position=position;
            slash.raycastTarget=false;
            slash.Begin(alternate);
        }

        private void OnDisable()
        {
            if (playing!=null) StopCoroutine(playing);
            playing=null;
            Release();
        }

        private void Release()
        {
            if (hiddenGroup)
            {
                hiddenGroup.alpha=oldAlpha;
                if (ownsGroup) Destroy(hiddenGroup);
            }
            if (hidSlot && slot) slot.forceRenderingOff=oldForceOff;
            if (preview) { preview.SetActive(false); Destroy(preview); }
            hidSlot=false;
            hiddenGroup=null;
            preview=null;
            original=null;
        }
    }
}


