namespace KnovaHub.DomainLayer.Exceptions;

public class CompanyInactiveException : Exception
{
    public CompanyInactiveException()
        : base("Tu empresa se encuentra desactivada. " +
               "Contacta con el Administrador de Plataforma.")
    {
    }
}