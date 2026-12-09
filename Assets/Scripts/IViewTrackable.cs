using UnityEngine;


public interface IViewTrackable
{
  float MaxViewDistance { get; }
  Bounds ViewBounds { get; }
  void OnEnterView() { }
  void OnExitView() { }
  void WhileInView() { }
  void WhileNotInView() { }
}