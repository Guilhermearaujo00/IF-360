using System.Collections;
using UnityEngine;

namespace IF360
{
    /// <summary>
    /// Alinhamento vertical determinístico dos NPCs estacionários ao solo.
    /// Usa Terrain.SampleHeight como fonte de altura do chão (independente de TerrainCollider/física)
    /// e um offset serializado (pivô da raiz -> sola dos pés) medido no Editor, para comportamento
    /// idêntico no Editor, Windows Standalone e WebGL, inclusive no fluxo Menu -> Campus.
    /// Não altera X/Z, rotação nem escala.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public class NPCGroundAlignment : MonoBehaviour
    {
        [Header("Alinhamento Determinístico (Build)")]
        [Tooltip("Offset entre o pivô (raiz) do NPC e a sola dos pés, medido no Editor com o NPC correto. RootY = terrainHeight + pivotToFeetOffset.")]
        [SerializeField] private float pivotToFeetOffset;

        [Header("Debug")]
        [Tooltip("Se true, exibe logs detalhados do alinhamento no console.")]
        [SerializeField] private bool logDiagnostico = false;

        private Animator animator;

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>(true);
        }

        private void Start()
        {
            StartCoroutine(RotinaAlinhamento());
        }

        /// <summary>
        /// Aguarda terreno/física/pose estáveis e aplica alinhamento determinístico.
        /// </summary>
        private IEnumerator RotinaAlinhamento()
        {
            // Aguarda o terreno ativo (crítico no fluxo Menu -> Campus em build)
            yield return new WaitUntil(() => Terrain.activeTerrain != null);

            // Aguarda passo de física e fim de frame para estabilização de cena/animação
            yield return new WaitForFixedUpdate();
            yield return new WaitForEndOfFrame();

            PrepararAvaliacao();
            AplicarAlinhamentoDeterministico();

            // Revalidação determinística para confirmar estabilidade
            yield return null;
            yield return new WaitForEndOfFrame();

            PrepararAvaliacao();
            AplicarAlinhamentoDeterministico();
        }

        /// <summary>
        /// Força avaliação de pose e sincronização de transforms antes de posicionar.
        /// </summary>
        private void PrepararAvaliacao()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>(true);

            if (animator != null)
                animator.Update(0f);

            Physics.SyncTransforms();
        }

        /// <summary>
        /// Aplica posicionamento determinístico: rootY = terrainHeight + pivotToFeetOffset.
        /// Não depende de Bounds ou Raycast em tempo de execução.
        /// </summary>
        public void AplicarAlinhamentoDeterministico()
        {
            Terrain terreno = Terrain.activeTerrain;
            if (terreno == null)
            {
                if (logDiagnostico)
                    Debug.LogWarning($"[NPCGroundAlignment] {name}: Terrain.activeTerrain nulo; alinhamento adiado/ignorado.");
                return;
            }

            Vector3 pos = transform.position;
            float terrainHeight = terreno.SampleHeight(pos) + terreno.transform.position.y;
            float novoY = terrainHeight + pivotToFeetOffset;

            transform.position = new Vector3(pos.x, novoY, pos.z);

            if (logDiagnostico)
            {
                Debug.Log($"[NPCGroundAlignment] {name}: terrainHeight={terrainHeight:F6}, pivotToFeetOffset={pivotToFeetOffset:F6}, rootY={novoY:F6}");
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Medir e Gravar pivotToFeetOffset (Editor)")]
        private void MedirEGravarOffsetEditor()
        {
            animator = GetComponentInChildren<Animator>(true);
            if (animator != null)
                animator.Update(0f);
            Physics.SyncTransforms();

            float minFootY;
            if (!TentarObterMinFootY(out minFootY))
            {
                Debug.LogWarning($"[NPCGroundAlignment] {name}: não foi possível medir a sola dos pés (ossos Humanoid não encontrados).");
                return;
            }

            UnityEditor.Undo.RecordObject(this, "Gravar pivotToFeetOffset");
            pivotToFeetOffset = transform.position.y - minFootY;
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"[NPCGroundAlignment] {name}: pivotToFeetOffset gravado = {pivotToFeetOffset:F6} (rootY={transform.position.y:F6}, minFootY={minFootY:F6}).");
        }

        [ContextMenu("Aplicar Alinhamento Determinístico Agora (Editor)")]
        private void AplicarDeterministicoEditor()
        {
            PrepararAvaliacao();
            UnityEditor.Undo.RecordObject(transform, "Aplicar Alinhamento Determinístico");
            AplicarAlinhamentoDeterministico();
            UnityEditor.EditorUtility.SetDirty(gameObject);
        }

        private bool TentarObterMinFootY(out float minFootY)
        {
            minFootY = float.MaxValue;
            bool encontrou = false;

            if (animator != null && animator.isHuman)
            {
                HumanBodyBones[] ossos = {
                    HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
                    HumanBodyBones.LeftToes, HumanBodyBones.RightToes
                };

                foreach (var osso in ossos)
                {
                    Transform t = animator.GetBoneTransform(osso);
                    if (t == null) continue;
                    if (!encontrou || t.position.y < minFootY)
                    {
                        minFootY = t.position.y;
                        encontrou = true;
                    }
                }
            }

            return encontrou;
        }
#endif
    }
}
