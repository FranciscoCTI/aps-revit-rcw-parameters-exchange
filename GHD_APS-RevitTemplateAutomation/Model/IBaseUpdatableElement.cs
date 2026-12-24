using System.ComponentModel;

namespace GHD_RevitTemplateAutomation.Models
{
    internal interface IBaseUpdatableElement:INotifyPropertyChanged
    {
        void AtPropertyChanged(string nombre);
    }
}
