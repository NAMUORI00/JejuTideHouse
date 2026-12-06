using UdonSharp;
using UnityEngine;
using UnityEngine.Serialization;
using JejuCozyLoft;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class TideDial : UdonSharpBehaviour
{
    public JejuTimeWeatherController weather;
    [FormerlySerializedAs("changeTime")]
    public bool restoreAutomaticWeather;
    public override void Interact()
    {
        if (restoreAutomaticWeather) weather.SetAutomaticWeather();
        else weather.CycleWeatherMode();
    }
}
