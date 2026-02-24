#pragma warning disable 0649

using System.Collections;
using UnityEditor;
using UnityEngine;
using Watermelon;

namespace Watermelon.JellyMerge
{
    public class CellBehaviour : MonoBehaviour
    {
        [SerializeField]
        private Transform graphicsHolderTransform;

        private Animator animator;
        private IPool jellyCubePool;
        private JellyBehaviour jellyRef;

        private PostMoveAction action;
        private bool wasMoved = false;
        private bool showHitParticle = false;

        private int hideParameter;

        private CellType cellType;
        public CellType CellType
        {
            get { return cellType; }
        }

        private bool isBorder;
        public bool IsBorder
        {
            get { return isBorder; }
        }

        public bool IsMovable
        {
            get { return cellType != CellType.None && !isBorder; }
        }

        public Vector2Int IndexPosition
        {
            get { return new Vector2Int((int)transformRef.position.x, (int)transformRef.position.z); }
        }

        public Vector3 Position
        {
            get { return transformRef.position; }
        }

        private static float animationTime = 0.2f;
        public static float AnimationTime
        {
            get { return animationTime; }
        }

        protected Transform transformRef;

        protected void Awake()
        {
            transformRef = transform;
            animator = GetComponent<Animator>();

            hideParameter = Animator.StringToHash("Hide");
        }

        public void Init(CellType cellColor)
        {
            action = PostMoveAction.None;
            transformRef.localScale = Vector3.one;

            cellType = cellColor;

            InitPools();
            InitGraphics();
        }

        private void InitPools()
        {
            jellyCubePool = PoolManager.GetPoolByName("JellyCube");
        }

        public void InitGraphics()
        {
            jellyRef = jellyCubePool.GetPooledObject().SetPosition(transformRef.position).GetComponent<JellyBehaviour>();
            jellyRef.Init(graphicsHolderTransform, cellType);
        }

        public void Move(Vector2Int vector, PostMoveAction action)
        {
            this.action = action;
            wasMoved = true;

            if (vector != Vector2Int.zero)
            {
                transformRef.DOMove(transformRef.position + new Vector3(vector.x, 0f, vector.y), animationTime).SetEasing(Ease.Type.SineIn).OnComplete(() => OnMovementComplete());
            }
            else
            {
                transformRef.DOMove(transformRef.position + Vector3.zero, animationTime).SetEasing(Ease.Type.SineIn).OnComplete(() => OnMovementComplete());
            }
        }

        public void OnMovementComplete()
        {
            if (action == PostMoveAction.Upgrade)
            {
                jellyRef.Init(graphicsHolderTransform, cellType);
            }

            if (action == PostMoveAction.Disable)
            {
                gameObject.SetActive(false);
            }
            else
            {
                transformRef.position = new Vector3(Mathf.RoundToInt(transformRef.position.x), 0f, Mathf.RoundToInt(transformRef.position.z));
            }

            wasMoved = false;
            action = PostMoveAction.None;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (action != PostMoveAction.Disable)
            {
                if (wasMoved)
                {
                    showHitParticle = true;
                }
                else
                {
                    ShowHitParticle();
                }
            }
        }

        private void ShowHitParticle()
        {
            if (Random.Range(0f, 1f) < LevelController.ParticleSpawnChance)
            {
                ParticleCase particle = ParticlesController.PlayParticle("HitParticle").SetPosition(transformRef.position);

                PlaceHitParticle(particle.ParticleSystem.transform, LevelController.LastMove);

                particle.ParticleSystem.GetComponent<ParticleSetuper>().SetMaterial(ColorsController.GetColorMaterial(cellType));
            }
        }

        public void PlayHitAnimation(Vector2Int moveDirection)
        {
            StartCoroutine(HitAnimationCoroutine(moveDirection));
        }

        private IEnumerator HitAnimationCoroutine(Vector2Int moveDirection)
        {
            yield return new WaitForSeconds(animationTime * 0.9f);

            if (showHitParticle)
            {
                ShowHitParticle();
            }
            yield return new WaitForSeconds(animationTime * 0.1f);
            jellyRef?.Bounce();
        }

        private void PlaceHitParticle(Transform particle1, Vector2Int moveDirection)
        {
            particle1.position = transformRef.position.SetY(0.465f) + new Vector3(moveDirection.x, 0, moveDirection.y) * -0.4f;

            if (moveDirection == Vector2Int.up)
            {
                particle1.localEulerAngles = new Vector3(0f, 0f, 0f);
            }
            else if (moveDirection == Vector2Int.right)
            {
                particle1.localEulerAngles = new Vector3(0f, 90f, 0f);
            }
            else if (moveDirection == Vector2Int.down)
            {
                particle1.localEulerAngles = new Vector3(0f, 180f, 0f);
            }
            else if (moveDirection == Vector2Int.left)
            {
                particle1.localEulerAngles = new Vector3(0f, 270f, 0f);
            }
        }

        public void Hide()
        {
            animator.SetTrigger(hideParameter);
        }

        public void ShowDisappearedParticle()
        {
            ParticleCase particle = ParticlesController.PlayParticle("DisappearingParticle").SetPosition(transformRef.position);
            ParticleSystem particleSystem = particle.ParticleSystem;
            particleSystem.transform.eulerAngles = Vector3.right * 90f;

            ParticleSetuper particleSetuper = particleSystem.GetComponent<ParticleSetuper>();
            particleSetuper.SetMaterial(ColorsController.GetColorMaterial(cellType));
        }

        public void OnHideAnimationExit()
        {
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            LevelController.OnCellDeactivated();

            if (jellyRef != null)
            {
                jellyRef.Disable();
                jellyRef = null;
            }
        }

        private void OnDrawGizmos()
        {
            Handles.Label(transformRef.position, $"{IndexPosition.x}, {IndexPosition.y}");
        }
    }
}