using UnityEngine;


public interface IViewTrackable
{
    Bounds ViewBounds { get; }
    void OnEnterView() { }
    void OnExitView() { }
    void WhileInView() { }
    void WhileNotInView() { }
}