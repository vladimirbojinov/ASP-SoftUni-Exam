namespace CookBookApp.DTOs.User;

public class UserIndexModel
{
    public string Id { get; set; } = null!;

    public string UserName { get; set; } = null!;

    public bool IsAdmin { get; set; }
}
