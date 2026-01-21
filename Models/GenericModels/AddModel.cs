namespace KvarteretBackend.Models.Generic
{
    public abstract class AddModel<T>
    {
        public abstract T ToEntity();
    }
}
