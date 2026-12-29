namespace CampingRohani.Model
{
    /// <summary>
    /// Staff roles. One login for everyone at /admin; the dashboard shows what each role may use.
    /// Built now: SuperAdmin, Master, Admin. Suster and TransportPIC (and later Chaperone)
    /// are seeded as roles so accounts can be prepared, but their pages come later.
    /// </summary>
    public static class AppRoles
    {
        public const string SuperAdmin = "SuperAdmin";   // IT team: everything, all venues, accounts
        public const string Master = "Master";           // event director / lead committee
        public const string Admin = "Admin";             // committee: payment verification, recaps
        public const string Suster = "Suster";           // planned: proxy registration, own registrants
        public const string TransportPic = "TransportPIC"; // planned: own transport section

        public static readonly string[] All = { SuperAdmin, Master, Admin, Suster, TransportPic };

        // Comma-separated forms for [Authorize(Roles = ...)] and policies.
        public const string AdminRoles = SuperAdmin + "," + Master + "," + Admin;
    }

    public static class AppPolicies
    {
        // Any staff account: dashboard, logout.
        public const string Staff = "Staff";
        // Committee admins: payment verification, exports, logs.
        public const string Admin = "Admin";
    }

    public static class AppClaims
    {
        public const string FullName = "camproh:full_name";
        public const string VenueId = "camproh:venue_id";
    }
}
