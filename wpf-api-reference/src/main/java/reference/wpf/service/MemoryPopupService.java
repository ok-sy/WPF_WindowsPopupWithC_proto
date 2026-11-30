package reference.wpf.service;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.ObjectNode;
import org.springframework.core.io.ClassPathResource;
import org.springframework.stereotype.Service;
import server.domain.popup.wpf.*;
import server.service.core.popup.wpf.WpfResultFailures;
import server.web.api.payload.popup.wpf.WpfResultRequest;
import java.io.IOException;
import java.sql.SQLTransientException;
import java.time.Instant;
import java.util.*;
import static server.domain.popup.wpf.WpfResultItemResponse.Status.*;
import static server.domain.popup.wpf.WpfResultResponse.NextStatus.*;

/** 단일 테스트 사용자. TEXT 2건, DB 없음. 실서버 업무 처리/트랜잭션을 대체하지 않는다. */
@Service
public class MemoryPopupService {
    public static final int INTERVAL = 1800;
    private final ObjectMapper mapper;
    private final List<ObjectNode> samples = new ArrayList<>();
    private final Map<String, Delivery> deliveries = new LinkedHashMap<>();
    private final Map<String, WpfResultRequest> receipts = new LinkedHashMap<>();
    private final Set<String> completed = new HashSet<>();
    private final Map<String, Instant> deferred = new HashMap<>();

    private static final class Delivery {
        final String id, popupId;
        boolean closed;
        Delivery(String id, String popupId) { this.id=id; this.popupId=popupId; }
    }

    public MemoryPopupService(ObjectMapper mapper) throws IOException {
        this.mapper=mapper;
        try (var in=new ClassPathResource("samples/popups.json").getInputStream()) {
            for (JsonNode node : mapper.readTree(in)) samples.add((ObjectNode)node);
        }
    }
    private Optional<ObjectNode> candidate() {
        return samples.stream().filter(p -> {
            String id=p.path("popupId").asText();
            return !completed.contains(id) && !deferred.getOrDefault(id,Instant.EPOCH).isAfter(Instant.now());
        }).findFirst();
    }
    public synchronized ObjectNode query() {
        var response=mapper.createObjectNode().put("pollingIntervalSeconds",INTERVAL);
        var next=candidate();
        if(next.isEmpty()) return response.putNull("popup");
        ObjectNode popup=next.get().deepCopy();
        String id=popup.path("popupId").asText();
        Delivery delivery=deliveries.values().stream().filter(d -> !d.closed && d.popupId.equals(id)).findFirst()
            .orElseGet(() -> {var d=new Delivery(UUID.randomUUID().toString(),id);deliveries.put(d.id,d);return d;});
        popup.put("deliveryId",delivery.id);
        response.set("popup",popup);
        return response;
    }
    public synchronized int receiptCount(){return receipts.size();}
    public synchronized WpfResultResponse save(WpfResultRequest body,String scenario,boolean omitCode) {
        String id=body.resultId();
        WpfResultResponse response;
        String error=body.validationError();
        if(error!=null) response=reject(id,WpfResponseCodes.INVALID_RESULT,error);
        else {
            try {
                if(body.isErrorResult()) body.toErrorCommand(); else body.toCommand();
                String key=id.trim();
                if(receipts.containsKey(key)) response=saved(id,DUPLICATE,scenario);
                else if(scenario.startsWith("reject-")) response=reject(id,scenario.substring(7),"테스트 업무 검증 실패");
                else {
                    // 저장 전에 예외 주입. 영수증 및 전달 상태가 바뀌지 않음.
                    if("retryable".equals(scenario)) throw new IllegalStateException(new SQLTransientException("test transient"));
                    if("internal".equals(scenario)) throw new IllegalStateException("test unknown");
                    response=persist(body,key,scenario);
                }
            } catch(RuntimeException ex) {
                boolean transientFailure=WpfResultFailures.isTransient(ex);
                response=new WpfResultResponse(id,transientFailure?RETRYABLE_ERROR:INTERNAL_ERROR,null,
                    transientFailure?WpfResultFailures.RETRYABLE_CODE:WpfResultFailures.INTERNAL_CODE,
                    transientFailure?WpfResultFailures.RETRYABLE_MESSAGE:WpfResultFailures.INTERNAL_MESSAGE);
            }
        }
        return omitCode?new WpfResultResponse(response.resultId(),response.status(),response.nextStatus(),null,null):response;
    }
    private WpfResultResponse persist(WpfResultRequest body,String key,String scenario) {
        String deliveryId=body.deliveryId(),popupId=body.popupId();
        boolean error=body.isErrorResult();
        boolean noDelivery=deliveryId==null||deliveryId.isBlank();
        Delivery delivery=noDelivery?null:deliveries.get(deliveryId.trim());
        if(error&&noDelivery) {
            receipts.put(key,body); // 식별자 미확보: 전달 건 변경 금지
            return saved(body.resultId(),ACCEPTED,scenario);
        }
        if(delivery==null||(popupId!=null&&!popupId.isBlank()&&!delivery.popupId.equals(popupId.trim())))
            return reject(body.resultId(),WpfResponseCodes.INVALID_DELIVERY,"유효하지 않은 전달 건");
        if(delivery.closed) return reject(body.resultId(),WpfResponseCodes.DELIVERY_COMPLETED,"이미 결과가 저장된 전달 건");
        WpfResultType type=error?null:body.type();
        if(!error&&(type==WpfResultType.SUBMITTED||type==WpfResultType.VIDEO_WATCHED))
            return reject(body.resultId(),WpfResponseCodes.TYPE_MISMATCH,"TEXT 샘플에는 해당 결과 유형을 사용할 수 없음");
        if(!error&&type==WpfResultType.HIDDEN&&body.hideDays()==null)
            return reject(body.resultId(),WpfResponseCodes.INVALID_RESULT,"hideDays 필요");
        // synchronized 메모리 경계. 실제 Oracle 트랜잭션과 별개.
        if(error||type==WpfResultType.LATER) deferred.put(delivery.popupId,Instant.now().plusSeconds(INTERVAL));
        else if(type==WpfResultType.HIDDEN) deferred.put(delivery.popupId,Instant.now().plusSeconds(body.hideDays()*86400L));
        else completed.add(delivery.popupId);
        delivery.closed=true;
        receipts.put(key,body);
        return saved(body.resultId(),ACCEPTED,scenario);
    }
    private WpfResultResponse saved(String id,WpfResultItemResponse.Status status,String scenario) {
        if("next-unknown".equals(scenario))
            return new WpfResultResponse(id,status,null,WpfResultFailures.NEXT_STATUS_UNKNOWN_CODE,WpfResultFailures.NEXT_STATUS_UNKNOWN_MESSAGE);
        return new WpfResultResponse(id,status,candidate().isPresent()?AVAILABLE:EMPTY,null,null);
    }
    private static WpfResultResponse reject(String id,String code,String message) {
        return new WpfResultResponse(id,REJECTED,null,code,message);
    }
}
