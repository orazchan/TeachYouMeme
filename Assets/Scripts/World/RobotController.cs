// 迷友 the robot: shows emotions on its visor and plays body moves.
// OWNER: Programmer B.
//
// • No model yet? Leave "Model" empty: a placeholder robot is built from boxes (green head, black visor, pink eyes).
// • Visual A's model ready? Drag it into "Model", and drag the visor's Renderer into "Visor Renderer".
// • Visor faces: add Face_<emotion> textures to "Face Textures" (e.g. a texture named "Face_happy").
// • Real animations: tick "Use Animator" and give the Animator triggers named like the actions (bounce, jump…)
//   and the meme animations (Anim_Robot_Shocked…). Until then, simple code tweens are used.
//
// Listens to ActionDispatcher by itself (onEmotion, onBuddyAction). No Inspector wiring needed.
using System.Collections;
using System.Collections.Generic;
using TeachYouMeme.World;
using UnityEngine;

namespace TeachYouMeme.World
{
    public class RobotController : MonoBehaviour
    {
        public static RobotController Instance { get; private set; }

        [Header("Real model (optional)")]
        public GameObject model;
        public Renderer visorRenderer;
        public List<Texture2D> faceTextures = new List<Texture2D>();   // named Face_<emotion>
        public bool useAnimator = false;
        public Animator animator;

        public string CurrentEmotion { get; private set; } = "neutral";

        Transform body;                // the part we move/rotate
        GameObject eyeL, eyeR;         // placeholder eyes
        Vector3 bodyStartPos, bodyStartScale;
        Quaternion bodyStartRot;
        Coroutine moveRoutine;

        void Awake()
        {
            Instance = this;
            if (model == null) BuildPlaceholder();
            else body = model.transform;
            bodyStartPos = body.localPosition;
            bodyStartRot = body.localRotation;
            bodyStartScale = body.localScale;
        }

        void Start()
        {
            var d = FindObjectOfType<ActionDispatcher>();
            if (d != null)
            {
                d.onEmotion.AddListener(SetEmotion);
                d.onBuddyAction.AddListener(DoAction);
            }
            SetEmotion("neutral");
        }

        // ---------- emotions ----------

        public void SetEmotion(string emotion)
        {
            CurrentEmotion = emotion;
            // 1. Real face textures from Visual A
            var tex = faceTextures.Find(t => t != null && t.name == "Face_" + emotion);
            if (tex != null && visorRenderer != null)
            {
                Placeholder.SetTexture(visorRenderer.gameObject, tex);
                if (eyeL != null) { eyeL.SetActive(false); eyeR.SetActive(false); }   // the texture draws the eyes
                return;
            }

            // 2. Placeholder: change the pink eyes
            if (eyeL == null) return;
            Color c = Placeholder.Pink;
            Vector3 s = new Vector3(0.12f, 0.12f, 0.05f);
            float y = 0f, xShift = 0f;
            switch (emotion)
            {
                case "happy":    s = new Vector3(0.14f, 0.05f, 0.05f); break;
                case "laughing": s = new Vector3(0.15f, 0.03f, 0.05f); y = 0.02f; break;
                case "shocked":  s = new Vector3(0.18f, 0.18f, 0.05f); break;
                case "sad":      s = new Vector3(0.10f, 0.06f, 0.05f); y = -0.06f; c = Placeholder.Hex("#8FB8FF"); break;
                case "smug":     s = new Vector3(0.14f, 0.04f, 0.05f); xShift = 0.04f; break;
                case "thinking": s = new Vector3(0.09f, 0.09f, 0.05f); y = 0.07f; xShift = 0.05f; break;
                case "sleepy":   s = new Vector3(0.14f, 0.02f, 0.05f); y = -0.03f; break;
                case "cracked":  s = new Vector3(0.12f, 0.12f, 0.05f); c = Color.red; break;
                case "angry":    s = new Vector3(0.13f, 0.07f, 0.05f); c = Color.red; break;
            }
            eyeL.transform.localScale = s;
            eyeR.transform.localScale = s;
            eyeL.transform.localPosition = new Vector3(-0.17f + xShift, y, -0.03f);
            eyeR.transform.localPosition = new Vector3(0.17f + xShift, y, -0.03f);
            Placeholder.SetColor(eyeL, c);
            Placeholder.SetColor(eyeR, c);
        }

        // ---------- body moves ----------

        /// action: bounce, jump, laugh, shake, droop, spin, lie_flat, hide
        public void DoAction(string action)
        {
            if (useAnimator && animator != null) { animator.SetTrigger(action); return; }
            Play(action);
        }

        /// Meme animation names from memes.json (scene_3d.buddy_anim), e.g. "Anim_Robot_Shocked".
        public void PlayMemeAnim(string animName)
        {
            if (string.IsNullOrEmpty(animName)) return;
            if (useAnimator && animator != null) { animator.SetTrigger(animName); return; }
            string n = animName.Replace("Anim_Robot_", "");
            switch (n)
            {
                case "Shake": case "Angry": Play("shake"); break;
                case "Jump": case "Shocked": case "HandsToMouth": Play("jump"); break;
                case "Laugh": Play("laugh"); break;
                case "Droop": case "ProudCry": Play("droop"); break;
                case "Ghost": Play("hide"); break;
                case "WalkAway": Play("walk_away"); break;
                case "DismissWave": Play("spin"); break;
                default: Play("bounce"); break;   // Smug, Happy, Wink…
            }
        }

        /// Puts the robot back to normal (call at the start of each new meme).
        public void ResetPose()
        {
            if (moveRoutine != null) StopCoroutine(moveRoutine);
            body.localPosition = bodyStartPos;
            body.localRotation = bodyStartRot;
            body.localScale = bodyStartScale;
        }

        void Play(string action)
        {
            if (moveRoutine != null) StopCoroutine(moveRoutine);
            body.localPosition = bodyStartPos;
            body.localRotation = bodyStartRot;
            body.localScale = bodyStartScale;
            moveRoutine = StartCoroutine(Move(action));
        }

        IEnumerator Move(string action)
        {
            float t = 0f;
            switch (action)
            {
                case "lie_flat":   // stays until ResetPose / next action
                    body.localRotation = bodyStartRot * Quaternion.Euler(0, 0, 90);
                    body.localPosition = bodyStartPos + new Vector3(0.4f, 0.1f, 0);
                    yield break;
                case "hide":       // shrink, wait, come back
                    body.localScale = bodyStartScale * 0.4f;
                    yield return new WaitForSeconds(2.5f);
                    break;
                case "walk_away":
                    while (t < 1.2f) { t += Time.deltaTime; body.localPosition = bodyStartPos + new Vector3(t * 2f, 0, 0); yield return null; }
                    yield return new WaitForSeconds(0.8f);
                    break;
                default:
                    while (t < 0.8f)
                    {
                        t += Time.deltaTime;
                        float k = t / 0.8f, w = Mathf.Sin(k * Mathf.PI);
                        switch (action)
                        {
                            case "bounce": body.localPosition = bodyStartPos + Vector3.up * 0.15f * w; break;
                            case "jump":   body.localPosition = bodyStartPos + Vector3.up * 0.6f * w; break;
                            case "laugh":  body.localRotation = bodyStartRot * Quaternion.Euler(0, 0, Mathf.Sin(k * 25f) * 10f); break;
                            case "shake":  body.localPosition = bodyStartPos + Vector3.right * Mathf.Sin(k * 40f) * 0.08f; break;
                            case "droop":  body.localScale = Vector3.Scale(bodyStartScale, new Vector3(1f + 0.1f * w, 1f - 0.2f * w, 1f)); break;
                            case "spin":   body.localRotation = bodyStartRot * Quaternion.Euler(0, 360f * k, 0); break;
                        }
                        yield return null;
                    }
                    break;
            }
            body.localPosition = bodyStartPos;
            body.localRotation = bodyStartRot;
            body.localScale = bodyStartScale;
        }

        // ---------- placeholder robot ----------

        void BuildPlaceholder()
        {
            body = new GameObject("PlaceholderRobot").transform;
            body.SetParent(transform, false);
            Placeholder.Make(PrimitiveType.Cylinder, "Base", body, new Vector3(0, 0.1f, 0), new Vector3(0.6f, 0.1f, 0.6f), Placeholder.Green);
            Placeholder.Make(PrimitiveType.Cube, "Neck", body, new Vector3(0, 0.3f, 0), new Vector3(0.2f, 0.2f, 0.2f), Placeholder.Ink);
            Placeholder.Make(PrimitiveType.Cube, "Head", body, new Vector3(0, 0.75f, 0), new Vector3(0.9f, 0.7f, 0.6f), Placeholder.Green);
            var visor = Placeholder.Make(PrimitiveType.Cube, "Visor", body, new Vector3(0, 0.75f, -0.31f), new Vector3(0.72f, 0.42f, 0.04f), Placeholder.Ink);
            if (visorRenderer == null) visorRenderer = visor.GetComponent<Renderer>();
            var face = new GameObject("Eyes").transform;
            face.SetParent(body, false);
            face.localPosition = new Vector3(0, 0.75f, -0.31f);
            eyeL = Placeholder.Make(PrimitiveType.Sphere, "EyeL", face, Vector3.zero, Vector3.one * 0.12f, Placeholder.Pink);
            eyeR = Placeholder.Make(PrimitiveType.Sphere, "EyeR", face, Vector3.zero, Vector3.one * 0.12f, Placeholder.Pink);
            Placeholder.Make(PrimitiveType.Cylinder, "Antenna", body, new Vector3(0, 1.22f, 0), new Vector3(0.03f, 0.12f, 0.03f), Placeholder.Ink);
            Placeholder.Make(PrimitiveType.Sphere, "AntennaTip", body, new Vector3(0, 1.38f, 0), Vector3.one * 0.1f, Placeholder.Pink);
        }
    }
}
