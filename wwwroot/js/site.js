// Page behavior for the publish form.

var samplePayload = JSON.stringify({
    orderId: 'ord-12345',
    items: [{ sku: 'ABC-1', quantity: 2 }],
    total: 42.5,
    customer: { id: 7, name: 'Jane Doe' }
}, null, 2);

$(function () {
    // Headers: dynamic rows cloned from the <template>.
    $('#add-header').on('click', function () {
        $('#headers-rows').append($('#header-row-template').html());
    });
    $('#headers-table').on('click', '.row-remove', function () {
        $(this).closest('tr').remove();
    });

    // Payload helpers.
    $('#format-json').on('click', function () {
        var raw = $('#Payload').val();
        if (!raw.trim()) {
            return;
        }
        try {
            $('#Payload').val(JSON.stringify(JSON.parse(raw), null, 2));
        } catch (e) {
            alert('Payload is not valid JSON:\n' + e.message);
        }
    });
    $('#insert-sample').on('click', function () {
        $('#Payload').val(samplePayload);
    });

    // UUID generators for message_id / correlation_id.
    $('.gen-uuid').on('click', function () {
        $('#' + $(this).data('target')).val(crypto.randomUUID());
    });

    // Timestamp: manual input only when "now" is unchecked.
    function updateTimestamp() {
        $('#TimestampManual').prop('disabled', $('#TimestampNow').is(':checked'));
    }
    $('#TimestampNow').on('change', updateTimestamp);
    updateTimestamp();
});
