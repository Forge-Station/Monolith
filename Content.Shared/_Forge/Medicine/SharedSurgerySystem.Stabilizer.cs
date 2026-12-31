using Content.Shared._Forge.Medicine;

namespace Content.Shared._Shitmed.Medical.Surgery;

public abstract partial class SharedSurgerySystem
{
    [Dependency] private ForgeMedicineSystem _forgeMedicine = default!;

    /// <summary>What the surgical stabilizer in the patient's blood does to the speed of a step.</summary>
    public float ForgePatientSpeed(EntityUid body, bool inPod = false) =>
        _forgeMedicine.GetSurgerySpeed(body, inPod);
}
