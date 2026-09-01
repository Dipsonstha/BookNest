CKEDITOR.plugins.add('addiv',
    {
        init: function (editor) {
            var pluginName = 'addiv';
            editor.ui.addButton('addiv',
                {
                    label: 'Ad Space',
                    command: 'OpenWindow1',
                    icon: CKEDITOR.plugins.getPath('addiv') + 'ad.png'
                });
            var cmd = editor.addCommand('OpenWindow1', { exec: insertAdElement });
        }
    });
function insertAdElement(e) {
    e.insertHtml('<div class="siteadhere">Ad Space</div>');
}
