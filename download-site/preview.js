const screenshotLink = document.querySelector(".preview-trigger");
const screenshotDialog = document.querySelector(".preview-dialog");

if (typeof screenshotDialog?.showModal === "function") {
  const viewport = screenshotDialog.querySelector(".preview-viewport");
  const sizeButton = screenshotDialog.querySelector(".preview-size");

  screenshotLink.setAttribute("aria-haspopup", "dialog");
  screenshotLink.addEventListener("click", (event) => {
    if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;

    event.preventDefault();
    screenshotDialog.showModal();
  });

  sizeButton.addEventListener("click", () => {
    const actualSize = viewport.classList.toggle("is-actual-size");
    sizeButton.setAttribute("aria-pressed", String(actualSize));
    viewport.scrollTo(0, 0);
  });

  screenshotDialog.addEventListener("click", (event) => {
    if (event.target === screenshotDialog) screenshotDialog.close();
  });

  screenshotDialog.addEventListener("close", () => {
    viewport.classList.remove("is-actual-size");
    sizeButton.setAttribute("aria-pressed", "false");
    viewport.scrollTo(0, 0);
    screenshotLink.focus({ preventScroll: true });
  });
}
