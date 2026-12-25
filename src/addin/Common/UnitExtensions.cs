namespace TriviBIM.Addin.Common
{
    public static class UnitExtensions
    {
        private const double MillimetresPerFoot = 304.8;

        public static double MmToFoot(this double millimetres) => millimetres / MillimetresPerFoot;
    }
}
