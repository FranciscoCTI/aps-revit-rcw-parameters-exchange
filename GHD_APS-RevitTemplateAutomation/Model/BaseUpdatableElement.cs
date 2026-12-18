using System.ComponentModel;

namespace GHD_RevitTemplateAutomation.Models
{
    public class BaseUpdatableElement:IBaseUpdatableElement
    {
        public event PropertyChangedEventHandler PropertyChanged;

        public void AtPropertyChanged(string nombre)
        {
            if (PropertyChanged != null)
            {
                PropertyChanged(this, new PropertyChangedEventArgs(nombre));
            }
        }
    }
}
