namespace SmartDoor.Web.Models.ViewModels;

public class UserListItemViewModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RoleName { get; set; } = RoleNames.Member;
    public int CardCount { get; set; }
    public string Status { get; set; } = EntityStatus.Active;
}

