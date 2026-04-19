using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace App1
{
    public static class CorteCajaHelper
    {
        public static SolidColorBrush GetColorDiferencia(double diferencia)
        {
            if (diferencia == 0) return new SolidColorBrush(Colors.Green);
            if (diferencia < 0) return new SolidColorBrush(Colors.Red);
            return new SolidColorBrush(Colors.Orange);
        }
    }
}
