// Abre un <dialog> como modal: el foco no sale de él y Escape lo cierra (F032).
export function open(dialog) {
  if (!dialog.open) {
    dialog.showModal();
  }
}
