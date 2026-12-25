namespace CpPfmeaDigitalization.Services
{
    public static class PfmeaCalculator
    {
        public static (string Effect, string Prediction, string Ability, string AP) CalculateAP(int? S, int? O, int? D)
        {
            if (!S.HasValue || !O.HasValue || !D.HasValue) return ("", "", "", "");
            string effect = S >= 9 ? "Product or Plant Effect Very high" :
                            S >= 7 ? "Product or Plant Effect high" :
                            S >= 4 ? "Product or Plant Effect Moderate" :
                            S >= 2 ? "Product or Plant Effect Low" : "No discernible Effect";
            string prediction = O >= 8 ? "Very high" : O >= 6 ? "High" : O >= 4 ? "Moderate" : O >= 2 ? "Low" : "Very Low";
            string ability = D >= 7 ? "Low - Very low" : D >= 5 ? "Moderate" : D >= 2 ? "High" : "Very High";

            string ap = "L";

            if (S >= 9)
            {
                if (O >= 6) ap = "H";
                else if (O >= 4) ap = (D <= 1) ? "M" : "H";
                else if (O >= 2) ap = (D >= 7) ? "H" : (D >= 5 ? "M" : "L");
                else ap = "L";
            }
            else if (S >= 7)
            {
                if (O >= 6) ap = (O >= 6 && D <= 1) ? "M" : "H";
                else if (O >= 4) ap = (D >= 7) ? "H" : "M";
                else if (O >= 2) ap = (D >= 5) ? "M" : "L";
                else ap = "L";
            }
            else if (S >= 4)
            {
                if (O >= 8) ap = (D >= 5) ? "H" : "M";
                else if (O >= 6) ap = (D >= 2) ? "M" : "L";
                else if (O >= 4) ap = (D >= 7) ? "M" : "L";
                else ap = "L";
            }
            else if (S >= 2)
            {
                if (O >= 8 && D >= 5) ap = "M";
                else ap = "L";
            }
            else
            {
                ap = "L";
            }

            return (effect, prediction, ability, ap);
        }
    }
}
