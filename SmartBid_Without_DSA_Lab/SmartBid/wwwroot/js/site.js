// Shared client-side helpers. Auction decisions are always validated on the server.
document.addEventListener("DOMContentLoaded", () => {
  document.querySelectorAll("input[type='datetime-local']").forEach(input => {
    if (!input.value) {
      const d = new Date(Date.now() + 2 * 60 * 60 * 1000);
      d.setMinutes(d.getMinutes() - d.getTimezoneOffset());
      input.value = d.toISOString().slice(0, 16);
    }
  });
});
