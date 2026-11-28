using CampingRohani.Data;

namespace CampingRohani.Helper
{
    public class ClsCommon
    {
        private readonly CampingRohaniContext _context;

        public ClsCommon(CampingRohaniContext context)
        {
            _context = context;
        }

        public int AssignContactPerson(int RegionId)
        {
            /*
             * This function is to get the contact person based on RegionId
             * Assuming the region has more than one contact person, we can assign the contact person based on the least number of registrations assigned to them.
             */

            // Get the list of contact persons and their assigned registration counts
            var contactPersonsWithCounts = _context.ContactPersons
            .Select(cp => new
            {
                ContactPersonId = cp.ContactPersonId,
                RegionId = cp.RegionId,
                AssignedCount = cp.AssignedRegistrations.Count()
            }).Where(cp => cp.RegionId == RegionId)
            .ToList();

            // Find the contact person with the least number of assigned registrations
            var leastAssignedContactPerson = contactPersonsWithCounts
                .OrderBy(cp => cp.AssignedCount)
                .FirstOrDefault();

            return leastAssignedContactPerson != null ? leastAssignedContactPerson.ContactPersonId : 0;
        }
    }
}
