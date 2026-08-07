// A link between pages has no address of its own, so the click goes back to the application
window.docBitesDemo = (function () {
    var archive = null;

    return {
        listen: function (reference) {
            document.addEventListener('click', function (event) {
                var link = event.target.closest('a[data-page]');
                if (!link)
                    return;

                event.preventDefault();
                reference.invokeMethodAsync('OpenPageAsync', link.dataset.page, link.dataset.anchor || '');
            });
        },
        toArchiveUrl: function (bytes) {
            if (archive)
                URL.revokeObjectURL(archive);

            archive = URL.createObjectURL(new Blob([bytes], { type: 'application/zip' }));
            return archive;
        },
        highlight: function (element) {
            if (window.Prism && element)
                window.Prism.highlightAllUnder(element);
        },
        goTo: function (anchor) {
            var target = anchor ? document.getElementById(anchor) : null;
            (target || document.getElementById('documentation-page')).scrollIntoView({ block: 'start' });
        }
    };
})();
