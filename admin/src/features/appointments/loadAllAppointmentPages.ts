interface AppointmentPage<T> {
  items: T[];
  page: number;
  totalPages: number;
}

/** Calendar dates must use the complete range, while the list keeps server paging. */
export async function loadAllAppointmentPages<T>(
  fetchPage: (page: number) => Promise<AppointmentPage<T>>,
): Promise<T[]> {
  const items: T[] = [];
  let page = 1;
  let totalPages = 1;

  do {
    const result = await fetchPage(page);
    if (result.page !== page || !Array.isArray(result.items) || result.totalPages < 0) {
      throw new Error('The server returned an invalid appointment page.');
    }
    items.push(...result.items);
    totalPages = result.totalPages;
    page += 1;
  } while (page <= totalPages);

  return items;
}
