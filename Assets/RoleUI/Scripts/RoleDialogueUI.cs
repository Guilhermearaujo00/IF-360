using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoleUI
{
    /// <summary>
    /// Caixa de diálogo graffiti. É só a "vista": o seu DialogueManager continua mandando.
    /// Palavras entre [[colchetes duplos]] ganham marca-texto vermelha.
    /// </summary>
    public class RoleDialogueUI : MonoBehaviour
    {
        public static bool Ativo { get; private set; }

        static RoleDialogueUI _instancia;
        public static RoleDialogueUI Instancia
        {
            get
            {
                if (_instancia == null)
                {
                    var canvas = RoleUIKit.CriarCanvas("RoleDialogueUI", 150);
                    _instancia = canvas.gameObject.AddComponent<RoleDialogueUI>();
                    _instancia.Construir(canvas.transform);
                    DontDestroyOnLoad(canvas.gameObject);
                }
                return _instancia;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetarEstaticos()
        {
            _instancia = null;
            Ativo = false;
        }

        GameObject _caixa, _dica;
        TextMeshProUGUI _nome, _texto;
        Image _etiquetaFundo;
        Coroutine _rotina;
        bool _completo = true;

        void Construir(Transform raiz)
        {
            var caixa = RoleUIKit.Painel(raiz, "Caixa", RoleTheme.Paper, 5f);
            _caixa = caixa.gameObject;
            RoleUIKit.Ancorar(caixa, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 56f), new Vector2(1060f, 210f));

            var mt = RoleUIKit.MeioTomImg(caixa, "meio_tom", new Color(0f, 0f, 0f, .22f));
            RoleUIKit.Ancorar(mt.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-5f, 5f), new Vector2(240f, 130f));

            _texto = RoleUIKit.Texto(caixa, "texto", "", 32f, RoleTheme.Ink, RoleTheme.Body, TextAlignmentOptions.TopLeft);
            _texto.enableAutoSizing = true;
            _texto.fontSizeMin = 24f;
            _texto.fontSizeMax = 32f;
            _texto.overflowMode = TextOverflowModes.Page;
            RoleUIKit.Esticar(_texto.rectTransform, 44f, 48f, 44f, 56f);

            var et = RoleUIKit.Etiqueta(caixa, "etiqueta", "", RoleTheme.Green, 30f);
            _nome = et.texto;
            _etiquetaFundo = et.fundo;
            var er = et.raiz;
            er.anchorMin = er.anchorMax = new Vector2(0f, 1f);
            er.pivot = new Vector2(0f, .5f);
            er.anchoredPosition = new Vector2(30f, 0f);
            er.localRotation = Quaternion.Euler(0f, 0f, 2f);

            var dica = RoleUIKit.Dicas(caixa, "dica", RoleTheme.Ink, true, RoleStrings.DicaContinuarTecla + "|" + RoleStrings.DicaContinuarAcao);
            RoleUIKit.Ancorar(dica, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30f, 18f), Vector2.zero);
            _dica = dica.gameObject;

            _caixa.SetActive(false);
        }

        public void Mostrar(string nome, string texto, Color? corEtiqueta = null, float caracteresPorSegundo = 45f)
        {
            _caixa.SetActive(true);
            Ativo = true;
            _nome.text = nome;
            _etiquetaFundo.color = corEtiqueta ?? RoleTheme.Green;
            _texto.text = Destacar(texto);
            _texto.pageToDisplay = 1;
            _texto.ForceMeshUpdate();
            if (_rotina != null) StopCoroutine(_rotina);
            _completo = caracteresPorSegundo <= 0f;
            _texto.maxVisibleCharacters = _completo ? 99999 : 0;
            if (!_completo) _rotina = StartCoroutine(Digitar(caracteresPorSegundo));
            RoleUIEvents.DispararAbrir();
        }

        /// <summary>Chame ao apertar E. Retorna true se a fala já estava completa e na última página (vá para a próxima).</summary>
        public bool Avancar()
        {
            if (!_completo)
            {
                if (_rotina != null) StopCoroutine(_rotina);
                _texto.maxVisibleCharacters = 99999;
                _texto.ForceMeshUpdate();
                _completo = true;
                return false;
            }

            _texto.ForceMeshUpdate();
            if (_texto.pageToDisplay < _texto.textInfo.pageCount)
            {
                _texto.pageToDisplay++;
                return false;
            }

            return true;
        }

        /// <summary>Exibe a caixa para controle externo (sem iniciar digitação automática).</summary>
        public void ExibirCaixa()
        {
            if (_caixa == null) return;
            bool estavaAtivo = _caixa.activeSelf && Ativo;
            _caixa.SetActive(true);
            Ativo = true;
            if (_rotina != null)
            {
                StopCoroutine(_rotina);
                _rotina = null;
            }
            _completo = true;
            _texto.pageToDisplay = 1;
            _texto.maxVisibleCharacters = 99999;
            if (!estavaAtivo) RoleUIEvents.DispararAbrir();
        }

        /// <summary>Define o falante e aplica estilo da biblioteca, se existir.</summary>
        public void DefinirFalante(string nome, Color? corEtiqueta = null)
        {
            if (_nome != null) _nome.text = nome ?? string.Empty;
            Color cor = corEtiqueta ?? ObterCorFalante(nome);
            if (_etiquetaFundo != null) _etiquetaFundo.color = cor;
        }

        /// <summary>Define o conteúdo do texto para controle externo (sem digitação automática do RoleUI).</summary>
        public void DefinirConteudo(string texto, bool destacar = true)
        {
            if (_texto == null) return;
            if (_rotina != null)
            {
                StopCoroutine(_rotina);
                _rotina = null;
            }
            _texto.text = destacar ? Destacar(texto ?? string.Empty) : (texto ?? string.Empty);
            _texto.pageToDisplay = 1;
            _texto.maxVisibleCharacters = 99999;
            _texto.ForceMeshUpdate();
            _completo = true;
        }

        /// <summary>Mostra ou oculta o indicador de continuar.</summary>
        public void MostrarIndicador(bool visivel)
        {
            if (_dica != null) _dica.SetActive(visivel);
        }

        static Color ObterCorFalante(string nome)
        {
            var lib = Resources.Load<RoleSpeakerStyleLibrary>("RoleUI/RoleSpeakerStyleLibrary");
            if (lib != null && lib.TentarObterCor(nome, out var cor)) return cor;
            return RoleTheme.Green;
        }

        public void Esconder()
        {
            if (_caixa != null && !_caixa.activeSelf && !Ativo) return;
            if (_rotina != null)
            {
                StopCoroutine(_rotina);
                _rotina = null;
            }
            if (_caixa != null) _caixa.SetActive(false);
            Ativo = false;
            RoleUIEvents.DispararFechar();
        }

        static string Destacar(string t)
        {
            return t.Replace("[[", RoleStrings.MarcacaoDestaqueInicio).Replace("]]", RoleStrings.MarcacaoDestaqueFim);
        }

        IEnumerator Digitar(float cps)
        {
            int total = _texto.textInfo.characterCount;
            for (int i = 0; i <= total; i++)
            {
                _texto.maxVisibleCharacters = i;
                RoleUIEvents.DispararDigitar();
                yield return new WaitForSecondsRealtime(1f / cps);
            }
            _completo = true;
            _rotina = null;
        }

        void OnDisable() { Ativo = false; }

        void OnDestroy() { Ativo = false; }
    }
}
