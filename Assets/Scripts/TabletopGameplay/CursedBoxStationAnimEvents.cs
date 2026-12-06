using UnityEngine;

public class CursedBoxStationAnimEvents : MonoBehaviour
{
    public CursedBoxStation cursedBoxStation;

    public void OnCursedBoxStationStarted()
    {
        cursedBoxStation.ShouldShowStationVisuals(true);
    }

    public void OnCursedBoxStationEnded()
    {
        cursedBoxStation.ShouldShowStationVisuals(false);
    }
}
