function downloadFile(fileName, base64, mimeType) {
    const link = document.createElement('a');
    link.href = `data:${mimeType};base64,${base64}`;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
}

window.sidebarPin = {
    init: function () {
        const stored = localStorage.getItem('sidebarPinned');
        const pinned = stored !== null ? stored === '1' : window.innerWidth >= 992;
        const sidebar = document.querySelector('.app-sidebar');
        if (sidebar) sidebar.classList.toggle('app-sidebar--pinned', pinned);
        return pinned;
    },
    set: function (pinned) {
        const sidebar = document.querySelector('.app-sidebar');
        if (sidebar) sidebar.classList.toggle('app-sidebar--pinned', pinned);
        localStorage.setItem('sidebarPinned', pinned ? '1' : '0');
    }
};