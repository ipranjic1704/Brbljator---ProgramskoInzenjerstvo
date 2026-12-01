using Brbljator.Models;

namespace Brbljator.Services.Kvizovi;

// O + D: kontroler zna samo za ovo sučelje.
// Nova radnja nakon kviza = nova klasa + jedna registracija.
public interface IReakcijaNaZavrsenKviz
{
    Task ObradiAsync(Kviz kviz);
}
