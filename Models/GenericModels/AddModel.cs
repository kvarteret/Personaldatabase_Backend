using Newtonsoft.Json;

namespace KvarteretBackend.Models.Generic
{
    public abstract class AddModel<T>
    {
        public T ToEntity()
        {
            var modelString = JsonConvert.SerializeObject(this);
            return JsonConvert.DeserializeObject<T>(modelString);
        }
    }
}