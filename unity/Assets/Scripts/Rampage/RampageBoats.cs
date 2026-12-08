using UnityEngine;

// RampageGame's boats (scenes/city_view.gd _build_outskirts: BoatView.attach after the skyline): moored at the
// piers, in the bay and on the river, posed each frame with the kaiju where the sim has him.
public sealed partial class RampageGame
{
    BoatView boats;

    // Builds the boats and logs how many are moored.
    void BuildBoats(Shader lit, Transform root)
    {
        boats = new BoatView(sim, lit, root);
        Debug.Log("boats: " + boats.Moored());
    }

    // Logs how many boats moved, then disposes them.
    void DisposeBoats()
    {
        if (boats == null) return;
        Debug.Log("boats: " + boats.Moved());
        boats.Dispose();
    }
}
