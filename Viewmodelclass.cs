using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Tekla_Auto_Connection
{
    internal class Viewmodelclass : INotifyPropertyChanged
    {
        private ObservableCollection<string> _connectionList;

        public ObservableCollection<string> ConnectionList
        {
            get => _connectionList;
            set
            {
                _connectionList = value;
                OnPropertyChanged();
            }
        }
        private ObservableCollection<string> _attributeList;
        public ObservableCollection<string> AttributeList
        {
            get => _attributeList;
            set
            {
                _attributeList = value;
                OnPropertyChanged(nameof(AttributeList));
            }
        } 
        public Viewmodelclass()
        {
            ConnectionList = new ObservableCollection<string>();
        }

        public void UpdateConnections(IEnumerable<string> newConnections)
        {
            ConnectionList = new ObservableCollection<string>(newConnections);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}