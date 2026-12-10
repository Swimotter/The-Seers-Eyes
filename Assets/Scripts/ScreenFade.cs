using System.Collections;
using UnityEngine;


public class ScreenFade : MonoBehaviour
{
  private Renderer quadRenderer;
  private Material material;

  public static ScreenFade GetOrCreate(Camera camera)
  {
    ScreenFade fade = camera.GetComponent<ScreenFade>();
    if (fade == null)
    {
      fade = camera.gameObject.AddComponent<ScreenFade>();
    }
    return fade;
  }

  private void Awake()
  {
    GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
    quad.name = "ScreenFadeQuad";
    Destroy(quad.GetComponent<Collider>());
    quad.transform.SetParent(transform, false);
    quad.transform.localPosition = new Vector3(0f, 0f, 0.3f);
    quad.transform.localScale = Vector3.one * 3f;

    quadRenderer = quad.GetComponent<Renderer>();
    material = new Material(Shader.Find("Sprites/Default"));
    quadRenderer.material = material;
    SetAlpha(0f);
  }

  private void OnDestroy()
  {
    if (material != null)
    {
      Destroy(material);
    }
  }

  public IEnumerator FadeOut(float time)
  {
    yield return Fade(0f, 1f, time);
  }

  public IEnumerator FadeIn(float time)
  {
    yield return Fade(1f, 0f, time);
  }

  private IEnumerator Fade(float from, float to, float time)
  {
    float elapsed = 0f;
    while (elapsed < time)
    {
      elapsed += Time.unscaledDeltaTime;
      SetAlpha(Mathf.Lerp(from, to, elapsed / time));
      yield return null;
    }
    SetAlpha(to);
  }

  private void SetAlpha(float alpha)
  {
    material.color = new Color(0f, 0f, 0f, alpha);
    quadRenderer.enabled = alpha > 0f;
  }
}
