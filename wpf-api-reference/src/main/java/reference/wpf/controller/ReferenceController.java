package reference.wpf.controller;

import com.fasterxml.jackson.databind.node.ObjectNode;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.http.*;
import org.springframework.web.bind.annotation.*;
import reference.wpf.service.MemoryPopupService;
import server.web.api.payload.popup.wpf.WpfResultRequest;
import java.util.Map;
import java.util.Set;

/**
 * 두 업무 API와 API Demo 연결용 고정 토큰 stub. 테스트용 헤더는 실제 계약 아님.
 * 경로는 reference.query-path·result-path·login-path 설정값(기본 /p/api/wpf/...). WPF appsettings 경로와 맞춰 실행한다.
 */
@RestController
public class ReferenceController {
    public static final String TOKEN="reference-local-only";
    private final MemoryPopupService service;
    private final String queryMode,resultMode;
    private final boolean omitCode;
    private static final Set<String> QUERY=Set.of("normal","empty","empty-body","bad-json","wrong-type","invalid-popup","http401","http500");
    private static final Set<String> RESULT=Set.of("normal","retryable","internal","next-unknown","http400","http401","http500",
        "reject-R4000","reject-R4001","reject-R4002","reject-R4003","reject-R4004","reject-R4005","reject-R4006");
    public ReferenceController(MemoryPopupService service,@Value("${reference.query:normal}") String queryMode,
        @Value("${reference.result:normal}") String resultMode,@Value("${reference.omit-code:false}") boolean omitCode) {
        this.service=service;this.queryMode=queryMode;this.resultMode=resultMode;this.omitCode=omitCode;
        if(!QUERY.contains(queryMode)||!RESULT.contains(resultMode)) throw new IllegalArgumentException("Unknown reference scenario");
    }
    @PostMapping("${reference.login-path:/p/api/wpf/auth/login}")
    public Map<String,String> login(){return Map.of("accessToken",TOKEN,"tokenType","Bearer");}

    @PostMapping("${reference.query-path:/p/api/wpf/popups}")
    public ResponseEntity<?> query(@RequestHeader(value="Authorization",required=false) String auth,
        @RequestHeader(value="X-Reference-Query",required=false) String scenario) {
        if(!authorized(auth)) return ResponseEntity.status(401).build();
        String mode=scenario==null?queryMode:scenario;
        if(!QUERY.contains(mode)) return ResponseEntity.badRequest().build();
        return switch(mode) {
            case "http401" -> ResponseEntity.status(401).build();
            case "http500" -> ResponseEntity.status(500).build();
            case "empty-body" -> ResponseEntity.ok().build();
            case "bad-json" -> ResponseEntity.ok().contentType(MediaType.APPLICATION_JSON).body("{\"popup\":");
            case "empty" -> ResponseEntity.ok(Map.of("pollingIntervalSeconds",1800,"popup",com.fasterxml.jackson.databind.node.NullNode.getInstance()));
            case "wrong-type","invalid-popup" -> {
                ObjectNode response=service.query();
                if(response.get("popup") instanceof ObjectNode popup) {
                    if("wrong-type".equals(mode)) popup.putObject("width").put("invalid",true);
                    else popup.put("popupType","UNSUPPORTED");
                }
                yield ResponseEntity.ok(response);
            }
            default -> ResponseEntity.ok(service.query());
        };
    }
    @PostMapping("${reference.result-path:/p/api/wpf/popups/results}")
    public ResponseEntity<?> result(@RequestHeader(value="Authorization",required=false) String auth,
        @RequestHeader(value="X-Reference-Result",required=false) String scenario,
        @RequestHeader(value="X-Reference-Omit-Code",required=false) Boolean omit,
        @RequestBody WpfResultRequest body) {
        if(!authorized(auth)) return ResponseEntity.status(401).build();
        String mode=scenario==null?resultMode:scenario;
        if(!RESULT.contains(mode)) return ResponseEntity.badRequest().build();
        if(mode.startsWith("http")) return ResponseEntity.status(Integer.parseInt(mode.substring(4))).build();
        var response=service.save(body,mode,omit==null?omitCode:omit);
        System.out.printf("resultId=%s status=%s receipts=%d%n",response.resultId(),response.status(),service.receiptCount());
        return ResponseEntity.ok(response);
    }
    private boolean authorized(String auth){return ("Bearer "+TOKEN).equals(auth);}
}
